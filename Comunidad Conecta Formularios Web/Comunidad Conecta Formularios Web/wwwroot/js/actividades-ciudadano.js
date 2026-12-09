"use strict";
(() => {
    const api = window.CiudadanoApi;
    const base = "/api/ciudadano/actividades";
    const $ = id => document.getElementById(id);
    const lista = $("lista");
    let actividades = [];

    // Textos de la participación propia; los estados llegan normalizados desde el servidor.
    const TEXTO_PARTICIPACION = {
        "Inscrito": "Estás inscrito",
        "Asistió": "Asistencia registrada",
        "Cancelado": "Inscripción cancelada"
    };

    async function cargar() {
        const datos = await api.request(base);
        actividades = Array.isArray(datos) ? datos : [];

        $("total").textContent = actividades.length;
        $("misInscripciones").textContent = actividades.filter(a => a.miInscripcion).length;
        $("conCupos").textContent = actividades.filter(a => a.admiteInscripcion).length;
        renderizar();
    }

    function motivoSinInscripcion(a) {
        const abierta = a.estado === "Programada" || a.estado === "En curso";
        if (!abierta) return "No admite inscripciones";
        if (a.cupos > 0 && a.inscritos >= a.cupos) return "Sin cupos";
        return "Fecha cerrada";
    }

    function accion(a) {
        if (a.puedeCancelar) {
            return `<button type="button" class="danger" data-action="cancelar" data-id="${a.idActividad}">Cancelar inscripción</button>`;
        }

        if (a.miEstado === "Asistió") {
            return '<button type="button" disabled>Asistencia registrada</button>';
        }

        if (a.miEstado === "Inscrito") {
            return '<button type="button" disabled title="La actividad ya no permite cancelar la inscripción">Inscripción registrada</button>';
        }

        if (a.admiteInscripcion) {
            const texto = a.miEstado === "Cancelado" ? "Volver a inscribirme" : "Inscribirme";
            return `<button type="button" data-action="inscribir" data-id="${a.idActividad}">${texto}</button>`;
        }

        return `<button type="button" disabled>${api.escape(motivoSinInscripcion(a))}</button>`;
    }

    function renderizar() {
        const term = $("buscar").value.trim().toLocaleLowerCase("es");
        const datos = actividades.filter(a =>
            `${a.titulo} ${a.descripcion} ${a.lugar} ${a.organizador} ${a.estado}`
                .toLocaleLowerCase("es")
                .includes(term));

        if (!datos.length) {
            lista.innerHTML = `<p class="cm-vacio">${actividades.length ? "No hay actividades que coincidan con la búsqueda." : "No hay actividades programadas en este momento."}</p>`;
            return;
        }

        lista.innerHTML = datos.map(a => {
            const participacion = a.miEstado
                ? `<span class="cm-etiqueta-estado">${api.escape(TEXTO_PARTICIPACION[a.miEstado] || a.miEstado)}</span>`
                : "";
            const disponibles = Math.max(0, (a.cupos || 0) - (a.inscritos || 0));

            return `<article class="cm-card">
                <h3>${api.escape(a.titulo)}</h3>
                <div class="cm-meta">
                    <span>${a.fecha ? api.date(a.fecha) : "Fecha por confirmar"}</span>
                    <span>${api.escape(a.hora || "Hora por confirmar")}</span>
                    <span class="cm-etiqueta-estado">${api.escape(a.estado)}</span>
                    ${participacion}
                </div>
                <p>${api.escape(a.descripcion)}</p>
                <div class="cm-meta">
                    <span>📍 ${api.escape(a.lugar)}</span>
                    <span>Organiza: ${api.escape(a.organizador)}</span>
                    <span>${api.escape(a.inscritos)} / ${api.escape(a.cupos)} cupos ocupados · ${disponibles} disponibles</span>
                </div>
                <div class="cm-acciones">${accion(a)}</div>
            </article>`;
        }).join("");
    }

    lista.addEventListener("click", async event => {
        const button = event.target.closest("button[data-action]");
        if (!button) return;

        const id = Number(button.dataset.id);
        const action = button.dataset.action;

        if (action === "cancelar" && !(await Modales.confirmar({ titulo: "¿Cancelar tu inscripción?", mensaje: "El cupo quedará disponible para otra persona.", textoConfirmar: "Cancelar inscripción", textoCancelar: "Volver" }))) {
            return;
        }

        button.disabled = true;

        try {
            const result = await api.request(`${base}/${id}/inscripcion`, {
                method: action === "inscribir" ? "POST" : "DELETE"
            });
            await cargar();
            api.message($("mensajePagina"), result?.mensaje || "Inscripción actualizada.", false);
        } catch (error) {
            api.message($("mensajePagina"), error.message);
            button.disabled = false;
        }
    });

    $("buscar").addEventListener("input", renderizar);

    cargar().catch(error => {
        lista.innerHTML = `<p class="cm-vacio">No fue posible cargar las actividades: ${api.escape(error.message)}</p>`;
        api.message($("mensajePagina"), error.message);
    });
})();

"use strict";

const API_SOLICITUDES_CIUDADANO = "/api/ciudadano/solicitudes";

const listaSolicitudes = document.getElementById("listaSolicitudes");
const modalSolicitudCiudadano = document.getElementById("modalSolicitud");
const formularioSolicitudCiudadano = document.getElementById("formSolicitud");
const selectorCategoriaCiudadano = document.getElementById("categoriaSolicitud");
const selectorDepartamentoCiudadano = document.getElementById("departamentoSolicitud");
const selectorPrioridadCiudadano = document.getElementById("prioridadSolicitudCiudadano");
const mensajeSolicitudCiudadano = document.getElementById("mensajeSolicitud");
const mensajePaginaCiudadano = document.getElementById("mensajePagina");
const botonGuardarSolicitud = document.getElementById("btnGuardarSolicitud");

let misSolicitudes = [];
let departamentoPredeterminadoIdCiudadano = "";

async function solicitarApiCiudadano(url, opciones = {}) {
    const respuesta = await fetch(url, {
        ...opciones,
        credentials: "same-origin",
        cache: "no-store",
        headers: {
            Accept: "application/json",
            ...(opciones.body ? { "Content-Type": "application/json" } : {}),
            ...opciones.headers
        }
    });

    const texto = await respuesta.text();
    let datos = null;

    if (texto) {
        try {
            datos = JSON.parse(texto);
        } catch {
            datos = { mensaje: texto };
        }
    }

    if (!respuesta.ok) {
        const errores = datos?.errores && typeof datos.errores === "object"
            ? [...new Set(Object.values(datos.errores).flat().filter(Boolean))]
            : [];

        throw new Error(
            (errores.length > 1 ? errores.join(" ") : null) ||
            datos?.mensaje || errores[0] || datos?.title || `Error HTTP ${respuesta.status}`
        );
    }

    return datos;
}

function normalizarEstadoCiudadano(estado) {
    return String(estado ?? "")
        .normalize("NFD")
        .replace(/[̀-ͯ]/g, "")
        .trim()
        .toLocaleLowerCase("es");
}

function esEstadoCiudadano(estado, esperado) {
    return normalizarEstadoCiudadano(estado) === normalizarEstadoCiudadano(esperado);
}

function mostrarMensajePaginaCiudadano(texto, esError = false) {
    mensajePaginaCiudadano.textContent = texto;
    mensajePaginaCiudadano.style.color = esError ? "#c0392b" : "#25834f";
}

function escaparHtmlCiudadano(valor) {
    return String(valor ?? "").replace(/[&<>"']/g, caracter => ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;"
    })[caracter]);
}

function fechaSolicitudCiudadano(valor) {
    if (!valor) return "Fecha no disponible";
    const fecha = String(valor).slice(0, 10);
    const partes = fecha.split("-");
    if (partes.length !== 3) return fecha;
    return `${partes[2]}/${partes[1]}/${partes[0]}`;
}

function claseEstadoSolicitudCiudadano(estado) {
    if (esEstadoCiudadano(estado, "Resuelta")) return "resuelta";
    if (esEstadoCiudadano(estado, "Cancelada")) return "cancelada";
    if (esEstadoCiudadano(estado, "En proceso") || esEstadoCiudadano(estado, "Activa")) return "proceso";
    return "";
}

function botonAccionCiudadano(solicitud, accion, texto, permitido, motivo, clase = "") {
    return `<button type="button" class="sc-btn-accion ${clase}" data-accion="${accion}" data-id="${solicitud.idSolicitud}"
        ${permitido ? "" : `disabled title="${escaparHtmlCiudadano(motivo)}"`}>${texto}</button>`;
}

function notaSeguimientoCiudadano(solicitud) {
    if (esEstadoCiudadano(solicitud.estado, "En proceso")) {
        return "Tu solicitud tiene una ayuda en proceso. No puede editarse mientras se atiende.";
    }

    if (esEstadoCiudadano(solicitud.estado, "Resuelta")) {
        return "Tu solicitud fue atendida y se conserva en tu historial.";
    }

    if (esEstadoCiudadano(solicitud.estado, "Cancelada")) {
        return "Cancelaste esta solicitud. Se conserva en tu historial.";
    }

    return "";
}

function mostrarMensajeSolicitudCiudadano(texto, esError = false) {
    mensajeSolicitudCiudadano.textContent = texto;
    mensajeSolicitudCiudadano.style.color = esError ? "#c0392b" : "#25834f";
}

function renderizarMisSolicitudes() {
    const termino = document.getElementById("buscarSolicitud").value
        .trim().toLocaleLowerCase("es");
    const estadoFiltro = document.getElementById("filtroEstado").value;

    const resultados = misSolicitudes.filter(solicitud => {
        const coincideTexto = [
            solicitud.titulo,
            solicitud.descripcion,
            solicitud.categoria,
            solicitud.departamento
        ].some(valor => String(valor ?? "").toLocaleLowerCase("es").includes(termino));

        const coincideEstado = !estadoFiltro || esEstadoCiudadano(solicitud.estado, estadoFiltro);
        return coincideTexto && coincideEstado;
    });

    document.getElementById("totalSolicitudes").textContent = misSolicitudes.length;
    document.getElementById("totalPendientes").textContent =
        misSolicitudes.filter(s => esEstadoCiudadano(s.estado, "Pendiente")).length;
    document.getElementById("totalResueltas").textContent =
        misSolicitudes.filter(s => esEstadoCiudadano(s.estado, "Resuelta")).length;

    if (resultados.length === 0) {
        listaSolicitudes.innerHTML = `
            <div class="sc-vacio">
                ${misSolicitudes.length === 0
                    ? "Todavía no has publicado solicitudes. Usa «Nueva solicitud» para comenzar."
                    : "No hay solicitudes que coincidan con tu búsqueda."}
            </div>`;
        return;
    }

    listaSolicitudes.innerHTML = resultados.map(s => {
        const nota = notaSeguimientoCiudadano(s);

        return `
        <article class="sc-solicitud">
            <div class="sc-solicitud-cabecera">
                <div>
                    <h3>${escaparHtmlCiudadano(s.titulo)}</h3>
                    <div class="sc-meta">
                        <span>${escaparHtmlCiudadano(s.categoria)}</span>
                        <span>Departamento: ${escaparHtmlCiudadano(s.departamento || "Sin departamento")}</span>
                        <span>Publicada: ${fechaSolicitudCiudadano(s.fechaPublicacion)}</span>
                        <span>Prioridad: ${escaparHtmlCiudadano(s.prioridad)}</span>
                    </div>
                </div>
                <span class="sc-estado ${claseEstadoSolicitudCiudadano(s.estado)}">
                    ${escaparHtmlCiudadano(s.estado)}
                </span>
            </div>
            <p class="sc-descripcion">${escaparHtmlCiudadano(s.descripcion)}</p>
            ${nota ? `<p class="sc-nota">${escaparHtmlCiudadano(nota)}</p>` : ""}
            <div class="sc-acciones">
                ${botonAccionCiudadano(s, "editar", "Editar", s.puedeEditar, "Solo puedes editar solicitudes pendientes o activas sin ayuda en proceso.")}
                ${botonAccionCiudadano(s, "cancelar", "Cancelar solicitud", s.puedeCancelar, "Solo puedes cancelar solicitudes pendientes o activas sin ayuda en proceso.")}
                ${botonAccionCiudadano(s, "eliminar", "Eliminar", s.puedeEliminar, "No puede eliminarse porque tiene ayudas registradas; puedes cancelarla.", "eliminar")}
            </div>
        </article>`;
    }).join("");
}

async function cargarCatalogosSolicitudCiudadano() {
    const datos = await solicitarApiCiudadano(`${API_SOLICITUDES_CIUDADANO}/catalogos`);
    const categorias = datos?.categorias || [];
    const departamentos = datos?.departamentos || [];

    selectorCategoriaCiudadano.replaceChildren();
    const inicial = document.createElement("option");
    inicial.value = "";
    inicial.textContent = "Selecciona una categoría";
    selectorCategoriaCiudadano.appendChild(inicial);

    categorias.forEach(categoria => {
        const opcion = document.createElement("option");
        opcion.value = categoria.idCategoria;
        opcion.textContent = categoria.nombre;
        selectorCategoriaCiudadano.appendChild(opcion);
    });

    if (categorias.length === 0) {
        selectorCategoriaCiudadano.disabled = true;
        throw new Error("No hay categorías activas disponibles. Contacta al administrador.");
    }

    selectorDepartamentoCiudadano.replaceChildren();
    const departamentoInicial = document.createElement("option");
    departamentoInicial.value = "";
    departamentoInicial.textContent = "Selecciona un departamento";
    selectorDepartamentoCiudadano.appendChild(departamentoInicial);

    departamentos.forEach(departamento => {
        const opcion = document.createElement("option");
        opcion.value = departamento.idDepartamento;
        opcion.textContent = departamento.nombre;
        selectorDepartamentoCiudadano.appendChild(opcion);
    });

    departamentoPredeterminadoIdCiudadano = datos?.departamentoPredeterminadoId
        ? String(datos.departamentoPredeterminadoId)
        : "";
    selectorDepartamentoCiudadano.value = departamentoPredeterminadoIdCiudadano;

    if (departamentos.length === 0) {
        selectorDepartamentoCiudadano.disabled = true;
        throw new Error("No hay departamentos disponibles. Ejecuta la actualización de base de datos.");
    }
}

async function cargarMisSolicitudes() {
    misSolicitudes = await solicitarApiCiudadano(API_SOLICITUDES_CIUDADANO);
    renderizarMisSolicitudes();
}

function limpiarFormularioSolicitudCiudadano() {
    formularioSolicitudCiudadano.reset();
    document.getElementById("solicitudId").value = "";
    document.getElementById("tituloModal").textContent = "Nueva solicitud";
    botonGuardarSolicitud.textContent = "Publicar solicitud";
    selectorDepartamentoCiudadano.value = departamentoPredeterminadoIdCiudadano;
    selectorPrioridadCiudadano.value = "Media";
    mostrarMensajeSolicitudCiudadano("");
}

function abrirNuevaSolicitudCiudadano() {
    limpiarFormularioSolicitudCiudadano();
    modalSolicitudCiudadano.showModal();
}

function editarMiSolicitudCiudadano(id) {
    const solicitud = misSolicitudes.find(s => s.idSolicitud === id);
    if (!solicitud || !solicitud.puedeEditar) return;

    limpiarFormularioSolicitudCiudadano();
    document.getElementById("solicitudId").value = solicitud.idSolicitud;
    document.getElementById("tituloModal").textContent = "Editar mi solicitud";
    document.getElementById("tituloSolicitud").value = solicitud.titulo;
    document.getElementById("descripcionSolicitud").value = solicitud.descripcion;
    selectorCategoriaCiudadano.value = String(solicitud.idCategoria ?? "");
    selectorDepartamentoCiudadano.value = String(solicitud.idDepartamento ?? "");
    selectorPrioridadCiudadano.value =
        ["Alta", "Media", "Baja"].find(p => esEstadoCiudadano(p, solicitud.prioridad)) || "Media";
    botonGuardarSolicitud.textContent = "Guardar cambios";
    modalSolicitudCiudadano.showModal();
}

async function eliminarMiSolicitudCiudadano(id) {
    const solicitud = misSolicitudes.find(s => s.idSolicitud === id);
    if (!solicitud || !solicitud.puedeEliminar) return;

    const confirmar = await Modales.confirmar({ titulo: "¿Eliminar tu solicitud?", mensaje: `Se eliminará «${solicitud.titulo}». Esta acción no se puede deshacer.`, textoConfirmar: "Eliminar solicitud" });
    if (!confirmar) return;

    try {
        const resultado = await solicitarApiCiudadano(`${API_SOLICITUDES_CIUDADANO}/${id}`, {
            method: "DELETE"
        });
        await cargarMisSolicitudes();
        mostrarMensajePaginaCiudadano(resultado?.mensaje || "La solicitud se eliminó correctamente.");
    } catch (error) {
        mostrarMensajePaginaCiudadano(error.message, true);
    }
}

async function cancelarMiSolicitudCiudadano(id) {
    const solicitud = misSolicitudes.find(s => s.idSolicitud === id);
    if (!solicitud || !solicitud.puedeCancelar) return;

    const confirmar = await Modales.confirmar({ titulo: "¿Cancelar tu solicitud?", mensaje: `«${solicitud.titulo}» se conservará en tu historial como Cancelada.`, textoConfirmar: "Cancelar solicitud", textoCancelar: "Volver" });
    if (!confirmar) return;

    try {
        const resultado = await solicitarApiCiudadano(`${API_SOLICITUDES_CIUDADANO}/${id}/cancelar`, {
            method: "PUT"
        });
        await cargarMisSolicitudes();
        mostrarMensajePaginaCiudadano(resultado?.mensaje || "Tu solicitud se canceló.");
    } catch (error) {
        mostrarMensajePaginaCiudadano(error.message, true);
    }
}

formularioSolicitudCiudadano.addEventListener("submit", async evento => {
    evento.preventDefault();

    if (!formularioSolicitudCiudadano.reportValidity()) return;

    const id = document.getElementById("solicitudId").value;
    const datos = {
        idCategoria: Number(selectorCategoriaCiudadano.value),
        idDepartamento: Number(selectorDepartamentoCiudadano.value),
        prioridad: selectorPrioridadCiudadano.value,
        titulo: document.getElementById("tituloSolicitud").value.trim(),
        descripcion: document.getElementById("descripcionSolicitud").value.trim()
    };

    if (!datos.idCategoria || !datos.idDepartamento || !datos.prioridad || !datos.titulo || !datos.descripcion) {
        mostrarMensajeSolicitudCiudadano("Completa todos los campos obligatorios.", true);
        return;
    }

    botonGuardarSolicitud.disabled = true;
    botonGuardarSolicitud.textContent = "Guardando...";

    try {
        const resultado = await solicitarApiCiudadano(
            id ? `${API_SOLICITUDES_CIUDADANO}/${id}` : API_SOLICITUDES_CIUDADANO,
            {
                method: id ? "PUT" : "POST",
                body: JSON.stringify(datos)
            }
        );

        modalSolicitudCiudadano.close();
        limpiarFormularioSolicitudCiudadano();
        await cargarMisSolicitudes();

        mostrarMensajePaginaCiudadano(
            resultado?.mensaje ||
            (id ? "Tu solicitud se actualizó correctamente." : "Tu solicitud se publicó correctamente."));
    } catch (error) {
        mostrarMensajeSolicitudCiudadano(error.message, true);
    } finally {
        botonGuardarSolicitud.disabled = false;
        botonGuardarSolicitud.textContent =
            document.getElementById("solicitudId").value
                ? "Guardar cambios"
                : "Publicar solicitud";
    }
});

document.getElementById("btnNuevaSolicitud").addEventListener("click", abrirNuevaSolicitudCiudadano);
document.getElementById("btnCerrarModal").addEventListener("click", () => modalSolicitudCiudadano.close());
document.getElementById("btnCancelar").addEventListener("click", () => modalSolicitudCiudadano.close());
document.getElementById("buscarSolicitud").addEventListener("input", renderizarMisSolicitudes);
document.getElementById("filtroEstado").addEventListener("change", renderizarMisSolicitudes);

listaSolicitudes.addEventListener("click", evento => {
    const boton = evento.target.closest("button[data-accion]");
    if (!boton || boton.disabled) return;

    const id = Number(boton.dataset.id);
    if (!Number.isInteger(id) || id <= 0) return;

    if (boton.dataset.accion === "editar") editarMiSolicitudCiudadano(id);
    if (boton.dataset.accion === "cancelar") cancelarMiSolicitudCiudadano(id);
    if (boton.dataset.accion === "eliminar") eliminarMiSolicitudCiudadano(id);
});

async function inicializarSolicitudesCiudadano() {
    try {
        await cargarCatalogosSolicitudCiudadano();
        await cargarMisSolicitudes();
    } catch (error) {
        console.error("Error al cargar el módulo ciudadano de solicitudes:", error);
        listaSolicitudes.innerHTML = `<p class="sc-vacio">No fue posible cargar el módulo. ${escaparHtmlCiudadano(error.message)}</p>`;
        mensajePaginaCiudadano.textContent = error.message;
        mensajePaginaCiudadano.style.color = "#c0392b";
    }
}

inicializarSolicitudesCiudadano();

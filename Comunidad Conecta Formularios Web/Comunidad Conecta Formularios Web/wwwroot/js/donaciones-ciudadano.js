"use strict";
(() => {
    const api = window.CiudadanoApi;
    const base = "/api/ciudadano/donaciones";
    const $ = id => document.getElementById(id);
    const lista = $("lista");
    const listaRecibidas = $("listaRecibidas");
    const modal = $("modal");
    const form = $("form");
    let donaciones = [];
    let recibidas = [];

    const esDisponible = d => String(d.estado || "").trim().toLocaleLowerCase("es") === "disponible";
    const puntoEntrega = d => d.puntoEntrega
        ? `<p><strong>Punto de entrega:</strong> ${api.escape(d.puntoEntrega)}</p>`
        : "";

    async function cargarCatalogos() {
        const data = await api.request(`${base}/catalogos`);
        $("categoria").innerHTML = '<option value="">Selecciona una categoría</option>' +
            (data.categorias || []).map(c => `<option value="${c.idCategoria}">${api.escape(c.nombre)}</option>`).join("");
    }

    async function cargar() {
        const resultados = await Promise.all([
            api.request(base),
            api.request(`${base}/recibidas`)
        ]);
        donaciones = resultados[0] || [];
        recibidas = resultados[1] || [];

        $("total").textContent = donaciones.length;
        $("disponibles").textContent = donaciones.filter(esDisponible).length;
        $("otras").textContent = donaciones.filter(d => !esDisponible(d)).length;
        renderizar();
        renderizarRecibidas();
    }

    function renderizar() {
        const term = $("buscar").value.trim().toLocaleLowerCase("es");
        const datos = donaciones.filter(d => `${d.titulo} ${d.descripcion} ${d.categoria} ${d.nombreBeneficiario || ""} ${d.puntoEntrega || ""}`.toLocaleLowerCase("es").includes(term));
        if (!datos.length) {
            lista.innerHTML = `<p class="cm-vacio">${donaciones.length ? "No hay donaciones que coincidan con la búsqueda." : "Todavía no has publicado donaciones."}</p>`;
            return;
        }

        lista.innerHTML = datos.map(d => {
            const editable = esDisponible(d);
            const datosSeguimiento = d.nombreBeneficiario
                ? `<p><strong>Beneficiario:</strong> ${api.escape(d.nombreBeneficiario)}</p>
                   <p><strong>Asignada:</strong> ${api.date(d.fechaReserva)}</p>
                   ${d.fechaEntrega ? `<p><strong>Entregada:</strong> ${api.date(d.fechaEntrega)}</p>` : ""}`
                : "";
            return `<article class="cm-card"><h3>${api.escape(d.titulo)}</h3>
                <div class="cm-meta"><span>${api.escape(d.categoria)}</span><span>${api.date(d.fechaPublicacion)}</span><span class="cm-etiqueta-estado">${api.escape(d.estado)}</span></div>
                <p>${api.escape(d.descripcion)}</p>${puntoEntrega(d)}${datosSeguimiento}
                <div class="cm-acciones"><button type="button" data-action="edit" data-id="${d.idDonacion}" ${editable ? "" : "disabled"}>Editar</button><button type="button" class="danger" data-action="delete" data-id="${d.idDonacion}" ${editable ? "" : "disabled"}>Retirar</button></div>
            </article>`;
        }).join("");
    }

    function renderizarRecibidas() {
        if (!recibidas.length) {
            listaRecibidas.innerHTML = '<p class="cm-vacio">Todavía no tienes donaciones asignadas.</p>';
            return;
        }

        listaRecibidas.innerHTML = recibidas.map(d => `
            <article class="cm-card">
                <h3>${api.escape(d.titulo)}</h3>
                <div class="cm-meta"><span>${api.escape(d.categoria)}</span><span class="cm-etiqueta-estado">${api.escape(d.estado)}</span></div>
                <p>${api.escape(d.descripcion)}</p>
                <p><strong>Donante:</strong> ${api.escape(d.donante)}</p>
                ${puntoEntrega(d)}
                <p><strong>Asignada:</strong> ${api.date(d.fechaReserva)}</p>
                <p><strong>Fecha de entrega:</strong> ${d.fechaEntrega ? api.date(d.fechaEntrega) : "Pendiente de entrega"}</p>
            </article>`).join("");
    }

    function abrir(d = null) {
        form.reset();
        $("id").value = d?.idDonacion || "";
        $("tituloModal").textContent = d ? "Editar donación" : "Nueva donación";
        $("titulo").value = d?.titulo || "";
        $("descripcion").value = d?.descripcion || "";
        $("categoria").value = d?.idCategoria || "";
        $("guardar").textContent = d ? "Guardar cambios" : "Publicar donación";
        api.message($("mensajeForm"), "", false);
        modal.showModal();
    }

    form.addEventListener("submit", async event => {
        event.preventDefault();
        if (!form.reportValidity()) return;

        const id = $("id").value;
        const body = {
            idCategoria: Number($("categoria").value),
            titulo: $("titulo").value.trim(),
            descripcion: $("descripcion").value.trim()
        };
        const button = $("guardar");
        button.disabled = true;
        button.textContent = "Guardando...";
        try {
            const result = await api.request(id ? `${base}/${id}` : base, {
                method: id ? "PUT" : "POST",
                body: JSON.stringify(body)
            });
            modal.close();
            await cargar();
            api.message($("mensajePagina"), result?.mensaje || "Donación guardada.", false);
        } catch (error) {
            api.message($("mensajeForm"), error.message);
        } finally {
            button.disabled = false;
            button.textContent = id ? "Guardar cambios" : "Publicar donación";
        }
    });

    lista.addEventListener("click", async event => {
        const button = event.target.closest("button[data-action]");
        if (!button) return;
        const d = donaciones.find(x => x.idDonacion === Number(button.dataset.id));
        if (!d) return;
        if (button.dataset.action === "edit") {
            abrir(d);
            return;
        }
        if (button.dataset.action === "delete" && await Modales.confirmar({ titulo: "¿Retirar la donación?", mensaje: `Se retirará la donación «${d.titulo}».`, textoConfirmar: "Retirar donación" })) {
            try {
                const result = await api.request(`${base}/${d.idDonacion}`, { method: "DELETE" });
                await cargar();
                api.message($("mensajePagina"), result?.mensaje || "Donación retirada.", false);
            } catch (error) {
                api.message($("mensajePagina"), error.message);
            }
        }
    });

    $("btnNueva").addEventListener("click", () => abrir());
    $("cerrar").addEventListener("click", () => modal.close());
    $("cancelar").addEventListener("click", () => modal.close());
    $("buscar").addEventListener("input", renderizar);

    Promise.all([cargarCatalogos(), cargar()]).catch(error => {
        lista.innerHTML = `<p class="cm-vacio">No fue posible cargar tus donaciones: ${api.escape(error.message)}</p>`;
        listaRecibidas.innerHTML = '<p class="cm-vacio">No fue posible cargar las donaciones asignadas.</p>';
        api.message($("mensajePagina"), error.message);
    });
})();

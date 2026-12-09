"use strict";
(() => {
    const api = window.CiudadanoApi;
    const base = "/api/ciudadano/ofertas";
    const $ = id => document.getElementById(id);
    const lista = $("lista"), modal = $("modal"), form = $("form");
    let ofertas = [], categorias = [];

    const esDisponible = o => String(o.estado || "").trim().toLocaleLowerCase("es") === "disponible";

    async function cargarCatalogos() {
        const data = await api.request(`${base}/catalogos`);
        categorias = data.categorias || [];
        $("categoria").innerHTML = `<option value="">Selecciona una categoría</option>` +
            categorias.map(c => `<option value="${c.idCategoria}">${api.escape(c.nombre)}</option>`).join("");
    }

    async function cargar() {
        ofertas = await api.request(base);
        $("total").textContent = ofertas.length;
        $("disponibles").textContent = ofertas.filter(esDisponible).length;
        $("vinculadas").textContent = ofertas.filter(o => o.tieneAyudaRelacionada).length;
        renderizar();
    }

    function renderizar() {
        const term = $("buscar").value.trim().toLocaleLowerCase("es");
        const datos = ofertas.filter(o => `${o.titulo} ${o.descripcion} ${o.categoria}`.toLocaleLowerCase("es").includes(term));
        if (!datos.length) {
            lista.innerHTML = `<p class="cm-vacio">${ofertas.length ? "No hay ofertas que coincidan con la búsqueda." : "Todavía no has publicado ofertas de ayuda."}</p>`;
            return;
        }
        lista.innerHTML = datos.map(o => {
            const bloqueada = o.tieneAyudaRelacionada || !esDisponible(o);
            return `<article class="cm-card">
                <h3>${api.escape(o.titulo)}</h3>
                <div class="cm-meta"><span>${api.escape(o.categoria)}</span><span>${api.date(o.fechaPublicacion)}</span><span class="cm-etiqueta-estado">${api.escape(o.estado)}</span></div>
                <p>${api.escape(o.descripcion)}</p>
                ${o.tieneAyudaRelacionada ? `<p class="cm-nota">Esta oferta ya está vinculada a una ayuda y no puede modificarse.</p>` : ""}
                <div class="cm-acciones">
                    <button type="button" data-action="edit" data-id="${o.idOferta}" ${bloqueada ? "disabled" : ""}>Editar</button>
                    <button type="button" class="danger" data-action="delete" data-id="${o.idOferta}" ${bloqueada ? "disabled" : ""}>Retirar</button>
                </div>
            </article>`;
        }).join("");
    }

    function abrir(oferta = null) {
        form.reset();
        $("id").value = oferta?.idOferta || "";
        $("tituloModal").textContent = oferta ? "Editar oferta" : "Nueva oferta";
        $("titulo").value = oferta?.titulo || "";
        $("descripcion").value = oferta?.descripcion || "";
        $("categoria").value = oferta?.idCategoria || "";
        $("guardar").textContent = oferta ? "Guardar cambios" : "Publicar oferta";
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
        const btn = $("guardar"); btn.disabled = true; btn.textContent = "Guardando...";
        try {
            const result = await api.request(id ? `${base}/${id}` : base, {
                method: id ? "PUT" : "POST", body: JSON.stringify(body)
            });
            modal.close(); await cargar();
            api.message($("mensajePagina"), result?.mensaje || "Publicación guardada.", false);
        } catch (error) { api.message($("mensajeForm"), error.message); }
        finally { btn.disabled = false; btn.textContent = id ? "Guardar cambios" : "Publicar oferta"; }
    });

    lista.addEventListener("click", async event => {
        const button = event.target.closest("button[data-action]");
        if (!button) return;
        const id = Number(button.dataset.id), offer = ofertas.find(o => o.idOferta === id);
        if (!offer) return;
        if (button.dataset.action === "edit") { abrir(offer); return; }
        if (button.dataset.action === "delete" && await Modales.confirmar({ titulo: "¿Retirar la oferta?", mensaje: `Se retirará la oferta «${offer.titulo}».`, textoConfirmar: "Retirar oferta" })) {
            try { const result = await api.request(`${base}/${id}`, { method: "DELETE" }); await cargar(); api.message($("mensajePagina"), result?.mensaje || "Oferta retirada.", false); }
            catch (error) { api.message($("mensajePagina"), error.message); }
        }
    });

    // Llegada desde "Para mí": se precarga una oferta nueva con la categoría de la solicitud
    // recomendada. Solo se publica si la persona la confirma; la vinculación la hace la administración.
    function abrirDesdeRecomendacion() {
        const parametros = new URLSearchParams(window.location.search);
        const idCategoria = Number(parametros.get("categoria"));
        const solicitud = (parametros.get("solicitud") || "").trim().slice(0, 80);

        if (!idCategoria && !solicitud) return;

        window.history.replaceState(null, "", window.location.pathname);

        abrir();

        if (categorias.some(c => c.idCategoria === idCategoria)) {
            $("categoria").value = String(idCategoria);
        }

        if (solicitud) {
            $("titulo").value = `Apoyo para: ${solicitud}`.slice(0, 100);
        }

        api.message(
            $("mensajeForm"),
            "Revisa y completa la descripción antes de publicar. La administración podrá vincular tu oferta con la solicitud recomendada.",
            false);
        $("descripcion").focus();
    }

    $("btnNueva").addEventListener("click", () => abrir());
    $("cerrar").addEventListener("click", () => modal.close());
    $("cancelar").addEventListener("click", () => modal.close());
    $("buscar").addEventListener("input", renderizar);

    Promise.all([cargarCatalogos(), cargar()])
        .then(abrirDesdeRecomendacion)
        .catch(error => {
            lista.innerHTML = `<p class="cm-vacio">No fue posible cargar tus ofertas: ${api.escape(error.message)}</p>`;
            api.message($("mensajePagina"), error.message);
        });
})();

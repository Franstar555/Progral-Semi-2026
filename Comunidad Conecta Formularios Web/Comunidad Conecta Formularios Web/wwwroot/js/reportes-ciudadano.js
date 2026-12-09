"use strict";
(() => {
    const api = window.CiudadanoApi;
    const base = "/api/ciudadano/reportes";
    const $ = id => document.getElementById(id);
    const lista = $("lista");
    const modal = $("modal");
    const form = $("form");
    let reportes = [];
    let departamentoPredeterminadoId = "";

    const normalizar = texto => String(texto ?? "")
        .normalize("NFD")
        .replace(/[̀-ͯ]/g, "")
        .trim()
        .toLocaleLowerCase("es");

    const esEstado = (estado, esperado) => normalizar(estado) === normalizar(esperado);

    function opciones(elementos, obtenerId, obtenerTexto, textoInicial) {
        return `<option value="">${api.escape(textoInicial)}</option>` +
            elementos.map(e => `<option value="${api.escape(obtenerId(e))}">${api.escape(obtenerTexto(e))}</option>`).join("");
    }

    async function cargarCatalogos() {
        const datos = await api.request(`${base}/catalogos`);
        const categorias = Array.isArray(datos?.categorias) ? datos.categorias : [];
        const departamentos = Array.isArray(datos?.departamentos) ? datos.departamentos : [];

        $("categoria").innerHTML = opciones(categorias, c => c.idCategoria, c => c.nombre, "Selecciona una categoría");
        $("departamento").innerHTML = opciones(departamentos, d => d.idDepartamento, d => d.nombre, "Selecciona un departamento");

        departamentoPredeterminadoId = datos?.departamentoPredeterminadoId
            ? String(datos.departamentoPredeterminadoId)
            : "";

        if (!categorias.length) {
            $("btnNuevo").disabled = true;
            throw new Error("No hay categorías activas para registrar reportes. Contacta al administrador.");
        }
    }

    async function cargar() {
        const datos = await api.request(base);
        reportes = Array.isArray(datos) ? datos : [];

        $("total").textContent = reportes.length;
        $("abiertos").textContent = reportes.filter(r => !esEstado(r.estado, "Resuelto")).length;
        $("resueltos").textContent = reportes.filter(r => esEstado(r.estado, "Resuelto")).length;
        renderizar();
    }

    function textoSeguimiento(r) {
        if (esEstado(r.estado, "Resuelto")) {
            return `Resuelto el ${api.date(r.fechaResolucion)}.`;
        }

        if (esEstado(r.estado, "En seguimiento")) {
            return "El equipo administrador está dando seguimiento a este reporte.";
        }

        return "Pendiente de revisión. Aún puedes editarlo o retirarlo.";
    }

    function renderizar() {
        const termino = normalizar($("buscar").value);
        const estado = $("filtroEstado").value;

        const datos = reportes.filter(r => {
            const coincideTexto = !termino ||
                normalizar(`${r.categoria} ${r.direccion} ${r.departamento} ${r.descripcion}`).includes(termino);
            const coincideEstado = !estado || esEstado(r.estado, estado);
            return coincideTexto && coincideEstado;
        });

        if (!datos.length) {
            lista.innerHTML = `<p class="cm-vacio">${reportes.length ? "No hay reportes que coincidan con los filtros." : "Todavía no has registrado reportes. Usa «Nuevo reporte» para informar una situación."}</p>`;
            return;
        }

        lista.innerHTML = datos.map(r => {
            const motivo = "Solo puedes modificar reportes pendientes de revisión.";
            const lugar = [r.direccion, r.departamento].filter(Boolean).join(", ") || "Lugar no indicado";

            return `<article class="cm-card">
                <h3>${api.escape(r.categoria)}</h3>
                <div class="cm-meta">
                    <span>📍 ${api.escape(lugar)}</span>
                    <span>Reportado: ${api.date(r.fecha)}</span>
                    <span class="cm-etiqueta-estado">${api.escape(r.estado)}</span>
                </div>
                <p>${api.escape(r.descripcion)}</p>
                <p class="cm-nota">${api.escape(textoSeguimiento(r))}</p>
                <div class="cm-acciones">
                    <button type="button" data-action="edit" data-id="${r.idReporte}" ${r.puedeEditar ? "" : `disabled title="${api.escape(motivo)}"`}>Editar</button>
                    <button type="button" class="danger" data-action="delete" data-id="${r.idReporte}" ${r.puedeEditar ? "" : `disabled title="${api.escape(motivo)}"`}>Retirar</button>
                </div>
            </article>`;
        }).join("");
    }

    function abrir(reporte = null) {
        form.reset();
        $("id").value = reporte?.idReporte || "";
        $("tituloModal").textContent = reporte ? "Editar reporte" : "Nuevo reporte";
        $("categoria").value = reporte?.idCategoria ? String(reporte.idCategoria) : "";
        $("departamento").value = reporte?.idDepartamento
            ? String(reporte.idDepartamento)
            : (reporte ? "" : departamentoPredeterminadoId);
        $("direccion").value = reporte?.direccion || "";
        $("descripcion").value = reporte?.descripcion || "";
        $("guardar").textContent = reporte ? "Guardar cambios" : "Enviar reporte";
        api.message($("mensajeForm"), "", false);
        modal.showModal();
    }

    form.addEventListener("submit", async event => {
        event.preventDefault();
        if (!form.reportValidity()) return;

        const id = $("id").value;
        const body = {
            idCategoria: Number($("categoria").value),
            idDepartamento: Number($("departamento").value),
            direccion: $("direccion").value.trim(),
            descripcion: $("descripcion").value.trim()
        };

        if (body.descripcion.length < 10) {
            api.message($("mensajeForm"), "Describe la situación con al menos 10 caracteres.");
            return;
        }

        const boton = $("guardar");
        boton.disabled = true;
        boton.textContent = "Guardando...";

        try {
            const resultado = await api.request(id ? `${base}/${id}` : base, {
                method: id ? "PUT" : "POST",
                body: JSON.stringify(body)
            });
            modal.close();
            await cargar();
            api.message($("mensajePagina"), resultado?.mensaje || "Reporte guardado.", false);
        } catch (error) {
            api.message($("mensajeForm"), error.message);
        } finally {
            boton.disabled = false;
            boton.textContent = id ? "Guardar cambios" : "Enviar reporte";
        }
    });

    lista.addEventListener("click", async event => {
        const boton = event.target.closest("button[data-action]");
        if (!boton || boton.disabled) return;

        const reporte = reportes.find(r => r.idReporte === Number(boton.dataset.id));
        if (!reporte) return;

        if (boton.dataset.action === "edit") {
            abrir(reporte);
            return;
        }

        if (boton.dataset.action === "delete" &&
            await Modales.confirmar({ titulo: "¿Retirar este reporte?", mensaje: "Esta acción no se puede deshacer.", textoConfirmar: "Retirar reporte" })) {
            try {
                const resultado = await api.request(`${base}/${reporte.idReporte}`, { method: "DELETE" });
                await cargar();
                api.message($("mensajePagina"), resultado?.mensaje || "Reporte retirado.", false);
            } catch (error) {
                api.message($("mensajePagina"), error.message);
            }
        }
    });

    $("btnNuevo").addEventListener("click", () => abrir());
    $("cerrar").addEventListener("click", () => modal.close());
    $("cancelar").addEventListener("click", () => modal.close());
    $("buscar").addEventListener("input", renderizar);
    $("filtroEstado").addEventListener("change", renderizar);

    Promise.all([cargarCatalogos(), cargar()]).catch(error => {
        if (!reportes.length) {
            lista.innerHTML = `<p class="cm-vacio">No fue posible cargar tus reportes: ${api.escape(error.message)}</p>`;
        }
        api.message($("mensajePagina"), error.message);
    });
})();

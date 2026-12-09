"use strict";
(() => {
    const api = window.CiudadanoApi;
    const base = "/api/ciudadano/mascotas";
    const $ = id => document.getElementById(id);
    const lista = $("lista");
    const modal = $("modal");
    const modalDetalles = $("modalDetalles");
    const form = $("form");
    let reportes = [];
    let fotoPreviewUrl = null;

    async function cargar() {
        reportes = await api.request(base);
        $("total").textContent = reportes.length;
        $("perdidas").textContent = reportes.filter(m => m.estado === "Perdida").length;
        $("encontradas").textContent = reportes.filter(m => m.estado !== "Perdida").length;
        renderizar();
    }

    function renderizar() {
        const term = $("buscar").value.trim().toLocaleLowerCase("es");
        const estado = $("filtroEstado").value;
        const datos = reportes.filter(m =>
            (!estado || m.estado === estado) &&
            `${m.nombre || ""} ${m.tipo || ""} ${m.raza || ""} ${m.color || ""} ${m.descripcion || ""}`
                .toLocaleLowerCase("es").includes(term)
        );

        if (!datos.length) {
            lista.innerHTML = `
                <p class="cm-vacio">
                    ${reportes.length
                        ? "No hay reportes que coincidan con los filtros."
                        : "Todavía no hay reportes de mascotas."}
                </p>`;
            return;
        }

        lista.innerHTML = datos.map(m => {
            const tieneFoto = Boolean(m.foto);
            const estado = String(m.estado || "");
            const nombre = m.nombre || m.tipo || "Mascota";

            return `
                <article class="cm-card cm-mascota-card">
                    <div class="cm-mascota-media">
                        ${tieneFoto ? `
                            <img
                                class="cm-mascota-imagen"
                                src="${api.escape(m.foto)}"
                                alt="Fotografía de ${api.escape(nombre)}"
                                loading="lazy">
                        ` : ""}
                        <div class="cm-mascota-placeholder" ${tieneFoto ? "hidden" : ""} aria-hidden="true">
                            <span>🐾</span>
                            <small>Fotografía no disponible</small>
                        </div>
                    </div>

                    <div class="cm-mascota-cuerpo">
                        <div class="cm-mascota-cabecera">
                            <div class="cm-mascota-identidad">
                                <h3>${api.escape(nombre)}</h3>
                                <span class="cm-mascota-tipo">
                                    ${api.escape(m.tipo || "Tipo no especificado")}
                                    ${m.raza ? ` · ${api.escape(m.raza)}` : ""}
                                </span>
                            </div>
                            <span class="cm-mascota-estado" data-estado="${api.escape(estado)}">
                                ${api.escape(estado || "Sin estado")}
                            </span>
                        </div>

                        <div class="cm-mascota-datos">
                            ${m.color ? `<span class="cm-mascota-dato">Color/señas: ${api.escape(m.color)}</span>` : ""}
                            <span class="cm-mascota-dato">Publicado: ${api.date(m.fechaReporte)}</span>
                        </div>

                        <p class="cm-mascota-descripcion">
                            ${api.escape(m.descripcion || "Sin descripción adicional.")}
                        </p>

                        ${m.esPropietario ? `
                            <span class="cm-mascota-propietario">Tu publicación</span>
                        ` : ""}

                        <div class="cm-mascota-acciones">
                            <button
                                type="button"
                                class="cm-btn-vermas"
                                data-action="view"
                                data-id="${m.idMascota}"
                                aria-label="Ver detalles de ${api.escape(nombre)}">
                                Ver más
                            </button>

                            ${m.esPropietario ? `
                                <button type="button" data-action="edit" data-id="${m.idMascota}">
                                    Editar reporte
                                </button>
                                <button type="button" class="danger" data-action="delete" data-id="${m.idMascota}">
                                    Eliminar
                                </button>
                            ` : ""}
                        </div>
                    </div>
                </article>`;
        }).join("");

        // Sustituir fotografías que no cargan por el mismo placeholder visual.
        lista.querySelectorAll(".cm-mascota-imagen").forEach(imagen => {
            imagen.addEventListener("error", () => {
                imagen.hidden = true;
                const placeholder = imagen.parentElement.querySelector(".cm-mascota-placeholder");
                if (placeholder) placeholder.hidden = false;
            }, { once: true });
        });
    }

    function abrirDetalles(m) {
        const nombre = m.nombre || m.tipo || "Mascota";
        const tieneFoto = Boolean(m.foto);

        $("detalleTitulo").textContent = nombre;
        $("detalleMedia").innerHTML = tieneFoto
            ? `
                <img
                    id="detalleImagen"
                    src="${api.escape(m.foto)}"
                    alt="Fotografía de ${api.escape(nombre)}">
                <div class="cm-detalle-placeholder" id="detallePlaceholder" hidden>
                    <span>🐾</span>
                    <small>Fotografía no disponible</small>
                </div>
              `
            : `
                <div class="cm-detalle-placeholder">
                    <span>🐾</span>
                    <small>Fotografía no disponible</small>
                </div>
              `;

        const campos = [
            ["Tipo", m.tipo || "No especificado"],
            ["Raza", m.raza || "No especificada"],
            ["Color o señas", m.color || "No especificado"],
            ["Estado del reporte", m.estado || "Sin estado"],
            ["Fecha de publicación", api.date(m.fechaReporte)]
        ];

        $("detalleDatos").innerHTML = campos.map(([etiqueta, valor]) => `
            <div class="cm-detalle-dato">
                <span>${api.escape(etiqueta)}</span>
                <strong>${api.escape(valor)}</strong>
            </div>
        `).join("");

        $("detalleDescripcion").textContent =
            m.descripcion || "No se proporcionó una descripción adicional.";

        const imagen = $("detalleImagen");
        if (imagen) {
            imagen.addEventListener("error", () => {
                imagen.hidden = true;
                const placeholder = $("detallePlaceholder");
                if (placeholder) placeholder.hidden = false;
            }, { once: true });
        }

        modalDetalles.showModal();
    }

    function limpiarPreview() {
        if (fotoPreviewUrl) URL.revokeObjectURL(fotoPreviewUrl);
        fotoPreviewUrl = null;
        $("vistaFoto").hidden = true;
        $("vistaFoto").removeAttribute("src");
    }

    function abrir(m = null) {
        form.reset();
        limpiarPreview();
        $("id").value = m?.idMascota || "";
        $("tituloModal").textContent = m ? "Editar reporte" : "Nuevo reporte de mascota";
        $("nombre").value = m?.nombre || "";
        $("tipo").value = m?.tipo || "";
        $("raza").value = m?.raza || "";
        $("color").value = m?.color || "";
        $("descripcion").value = m?.descripcion || "";
        $("estado").value = m?.estado || "Perdida";
        $("guardar").textContent = m ? "Guardar cambios" : "Publicar reporte";
        api.message(
            $("mensajeForm"),
            m?.foto ? "La fotografía actual se conserva si no seleccionas otra." : "",
            false
        );
        modal.showModal();
    }

    $("foto").addEventListener("change", () => {
        limpiarPreview();
        const file = $("foto").files?.[0];
        if (!file) return;

        if (file.size > 5 * 1024 * 1024) {
            $("foto").value = "";
            api.message($("mensajeForm"), "La imagen no puede superar 5 MB.");
            return;
        }

        fotoPreviewUrl = URL.createObjectURL(file);
        $("vistaFoto").src = fotoPreviewUrl;
        $("vistaFoto").hidden = false;
    });

    form.addEventListener("submit", async event => {
        event.preventDefault();
        if (!form.reportValidity()) return;

        let id = $("id").value;
        const body = {
            nombre: $("nombre").value.trim() || null,
            tipo: $("tipo").value.trim(),
            raza: $("raza").value.trim() || null,
            color: $("color").value.trim() || null,
            descripcion: $("descripcion").value.trim() || null,
            estado: $("estado").value
        };

        const btn = $("guardar");
        btn.disabled = true;
        btn.textContent = "Guardando...";

        try {
            let result;
            if (id) {
                result = await api.request(`${base}/${id}`, {
                    method: "PUT",
                    body: JSON.stringify(body)
                });
            } else {
                result = await api.request(base, {
                    method: "POST",
                    body: JSON.stringify(body)
                });
                id = String(result.idMascota);
                $("id").value = id;
            }

            const file = $("foto").files?.[0];
            if (file) {
                const data = new FormData();
                data.append("archivo", file);
                await api.request(`${base}/${id}/foto`, {
                    method: "POST",
                    body: data
                });
            }

            modal.close();
            await cargar();
            api.message($("mensajePagina"), result?.mensaje || "Reporte guardado.", false);
        } catch (error) {
            api.message($("mensajeForm"), error.message);
        } finally {
            btn.disabled = false;
            btn.textContent = $("id").value ? "Guardar cambios" : "Publicar reporte";
        }
    });

    lista.addEventListener("click", async event => {
        const button = event.target.closest("button[data-action]");
        if (!button) return;

        const mascota = reportes.find(x => x.idMascota === Number(button.dataset.id));
        if (!mascota) return;

        if (button.dataset.action === "view") {
            abrirDetalles(mascota);
            return;
        }

        // Las operaciones de edición y eliminación siguen limitadas
        // a las publicaciones del ciudadano autenticado.
        if (!mascota.esPropietario) return;

        if (button.dataset.action === "edit") {
            abrir(mascota);
            return;
        }

        if (button.dataset.action === "delete" && await Modales.confirmar({ titulo: "¿Eliminar el reporte?", mensaje: `Se eliminará el reporte de «${mascota.nombre || mascota.tipo}».`, textoConfirmar: "Eliminar reporte" })) {
            try {
                const result = await api.request(`${base}/${mascota.idMascota}`, { method: "DELETE" });
                await cargar();
                api.message($("mensajePagina"), result?.mensaje || "Reporte eliminado.", false);
            } catch (error) {
                api.message($("mensajePagina"), error.message);
            }
        }
    });

    $("btnNueva").addEventListener("click", () => abrir());
    $("cerrar").addEventListener("click", () => modal.close());
    $("cancelar").addEventListener("click", () => modal.close());
    $("cerrarDetalles").addEventListener("click", () => modalDetalles.close());
    $("cerrarDetallesPie").addEventListener("click", () => modalDetalles.close());
    modalDetalles.addEventListener("click", event => {
        if (event.target === modalDetalles) modalDetalles.close();
    });
    $("buscar").addEventListener("input", renderizar);
    $("filtroEstado").addEventListener("change", renderizar);
    modal.addEventListener("close", limpiarPreview);

    cargar().catch(error => {
        lista.innerHTML = `<p class="cm-vacio">No fue posible cargar reportes: ${api.escape(error.message)}</p>`;
        api.message($("mensajePagina"), error.message);
    });
})();

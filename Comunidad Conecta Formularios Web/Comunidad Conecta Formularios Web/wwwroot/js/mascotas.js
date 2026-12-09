"use strict";

// ============================================
// ELEMENTOS DEL DOCUMENTO
// ============================================

const galeria = document.getElementById("galeriaMascotas");

const buscar = document.getElementById("buscarMascota");
const filtroEstado = document.getElementById("filtroEstado");
const filtroEspecie = document.getElementById("filtroEspecie");

const modal = document.getElementById("modalMascota");
const modalDetalles = document.getElementById("modalDetalles");

const formulario = document.getElementById("formMascota");
const mensajeFormulario = document.getElementById("mensajeMascota");
const campoFotoMascota =
    document.getElementById("imagenMascota");

const archivoFotoMascota =
    document.getElementById("archivoFotoMascota");

const nombreArchivoMascota =
    document.getElementById("nombreArchivoMascota");

const btnEliminarFotoMascota =
    document.getElementById("btnEliminarFotoMascota");

const estadoEliminarFotoMascota =
    document.getElementById("estadoEliminarFotoMascota");

let fotoOriginalMascota = "";
let eliminarFotoPendiente = false;

const contenedorVistaPreviaMascota =
    document.getElementById("contenedorVistaPreviaMascota");

const vistaPreviaFotoMascota =
    document.getElementById("vistaPreviaFotoMascota");

let urlPreviaMascotaTemporal = null;

const selectUsuario = document.getElementById("usuarioMascota");
const selectUbicacion = document.getElementById("ubicacionMascota");

const API = "/api/mascotas";

let mascotas = [];

let catalogos = {
    usuarios: [],
    ubicaciones: []
};

// ============================================
// COMUNICACIÓN CON LA API
// ============================================

async function solicitarAPI(url, opciones = {}) {

    const esFormData = opciones.body instanceof FormData;

    const configuracion = {
        ...opciones,
        credentials: "same-origin",
        headers: {
            Accept: "application/json",

            ...(
                opciones.body && !esFormData
                    ? { "Content-Type": "application/json" }
                    : {}
            ),

            ...opciones.headers
        }
    };

    const respuesta = await fetch(url, configuracion);

    const contenido = await respuesta.text();

    let datos = null;

    if (contenido) {
        try {
            datos = JSON.parse(contenido);
        } catch {
            datos = { mensaje: contenido };
        }
    }

    if (!respuesta.ok) {
        throw new Error(
            datos?.mensaje ||
            datos?.title ||
            `Error HTTP ${respuesta.status}`
        );
    }

    return datos;
}

// ============================================
// FUNCIONES AUXILIARES
// ============================================

function escapar(texto) {

    return String(texto ?? "").replace(/[&<>"']/g, caracter => ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;"
    })[caracter]);
}

function obtenerFechaLocal() {

    const fecha = new Date();

    return new Date(
        fecha.getTime() -
        fecha.getTimezoneOffset() * 60000
    ).toISOString().slice(0, 10);
}

function fechaParaInput(fecha) {

    if (!fecha) return "";

    return String(fecha).slice(0, 10);
}

function formatoFecha(fecha) {

    const valor = fechaParaInput(fecha);

    if (!valor) return "Sin fecha";

    const [anio, mes, dia] = valor.split("-");

    return `${dia}/${mes}/${anio}`;
}

function claseEstado(estado) {

    const clases = {
        Perdida: "estado-proceso",
        Encontrada: "estado-entregada",
        "En adopción": "estado-disponible"
    };

    return clases[estado] || "estado-proceso";
}

function mostrarMensaje(texto, esError = true) {

    mensajeFormulario.style.color =
        esError ? "#c0392b" : "#25834f";

    mensajeFormulario.textContent = texto;
}

/*
 * Solo se muestran direcciones HTTP/HTTPS o rutas
 * relativas de imágenes dentro de uploads/mascotas.
 *
 * Las rutas físicas de Windows almacenadas actualmente
 * en SQL no son direcciones que el navegador pueda abrir.
 */

function obtenerUrlFoto(foto) {

    const valor = String(foto ?? "").trim();

    if (/^https?:\/\//i.test(valor)) {
        return valor;
    }

    if (
        valor.startsWith("/uploads/mascotas/") &&
        !valor.includes("..")
    ) {
        return valor;
    }

    return "";
}

function actualizarVistaPreviaFotoMascota(
    archivo = null,
    rutaGuardada = ""
) {

    if (urlPreviaMascotaTemporal) {
        URL.revokeObjectURL(urlPreviaMascotaTemporal);
        urlPreviaMascotaTemporal = null;
    }

    const origen = archivo
        ? URL.createObjectURL(archivo)
        : obtenerUrlFoto(rutaGuardada);

    if (!origen) {
        vistaPreviaFotoMascota.removeAttribute("src");
        contenedorVistaPreviaMascota.hidden = true;
        return;
    }

    if (archivo) {
        urlPreviaMascotaTemporal = origen;
    }

    vistaPreviaFotoMascota.onerror = () => {
        vistaPreviaFotoMascota.removeAttribute("src");
        contenedorVistaPreviaMascota.hidden = true;
    };

    vistaPreviaFotoMascota.src = origen;

    contenedorVistaPreviaMascota.hidden = false;
}


// ============================================
// CARGAR CATÁLOGOS
// ============================================

function llenarSelector(
    selector,
    elementos,
    obtenerId,
    obtenerTexto,
    textoInicial
) {

    selector.replaceChildren();

    const opcionInicial = document.createElement("option");

    opcionInicial.value = "";
    opcionInicial.textContent = textoInicial;

    selector.appendChild(opcionInicial);

    elementos.forEach(elemento => {

        const opcion = document.createElement("option");

        opcion.value = obtenerId(elemento);
        opcion.textContent = obtenerTexto(elemento);

        selector.appendChild(opcion);
    });
}

function renderizarCatalogos() {

    llenarSelector(
        selectUsuario,
        catalogos.usuarios,
        u => u.idUsuario,
        u => `${u.nombreCompleto} (${u.correo})`,
        "Sin usuario asignado"
    );

    llenarSelector(
        selectUbicacion,
        catalogos.ubicaciones,
        u => u.idUbicacion,
        u => u.nombre,
        "Sin ubicación asignada"
    );
}

async function cargarCatalogos() {

    catalogos = await solicitarAPI(`${API}/catalogos`);

    renderizarCatalogos();
}

// ============================================
// CARGAR MASCOTAS
// ============================================

async function cargarMascotas() {

    mascotas = await solicitarAPI(API);

    renderizarMascotas();
}

// ============================================
// ESTADÍSTICAS
// ============================================

function actualizarResumen() {

    document.getElementById("totalMascotas").textContent =
        mascotas.length;

    document.getElementById("totalPerdidas").textContent =
        mascotas.filter(m => m.estado === "Perdida").length;

    document.getElementById("totalAdopcion").textContent =
        mascotas.filter(m => m.estado === "En adopción").length;
}

// ============================================
// RENDERIZAR GALERÍA
// ============================================

function renderizarMascotas() {

    const termino = buscar.value
        .trim()
        .toLocaleLowerCase("es");

    const resultados = mascotas.filter(m => {

        const coincideTexto = [
            m.nombre,
            m.tipo,
            m.raza,
            m.color,
            m.usuario,
            m.ubicacion,
            m.descripcion,
            m.idMascota
        ].some(valor =>
            String(valor ?? "")
                .toLocaleLowerCase("es")
                .includes(termino)
        );

        const coincideEstado =
            !filtroEstado.value ||
            m.estado === filtroEstado.value;

        const coincideEspecie =
            !filtroEspecie.value ||
            m.tipo === filtroEspecie.value;

        return coincideTexto &&
            coincideEstado &&
            coincideEspecie;
    });

    if (resultados.length === 0) {

        galeria.innerHTML = `
            <div class="mascota-vacio">
                <strong>No se encontraron reportes.</strong><br>
                Prueba con otro término o cambia los filtros.
            </div>
        `;

    } else {

        galeria.innerHTML = resultados.map(m => {

            const foto = obtenerUrlFoto(m.foto);

            return `
                <article class="mascota-card">

                    ${foto
                    ? `<img
                                class="mascota-foto"
                                src="${escapar(foto)}"
                                alt="Fotografía de ${escapar(m.nombre || "mascota")}"
                                loading="lazy">`
                    : ""
                }

                    <div
                        class="mascota-sin-foto"
                        ${foto ? "hidden" : ""}
                        aria-hidden="true">
                        ♡
                    </div>

                    <div class="mascota-cuerpo">

                        <div class="mascota-titulo">

                            <div>
                                <h3>${escapar(m.nombre || "Sin nombre")}</h3>

                                <p class="mascota-especie">
                                    ${escapar(m.tipo)}
                                </p>
                            </div>

                            <span class="estado ${claseEstado(m.estado)}">
                                ${escapar(m.estado)}
                            </span>

                        </div>

                        <p class="mascota-ubicacion">
                            Ubicación: ${escapar(m.ubicacion || "No disponible")}<br>
                            Fecha: ${formatoFecha(m.fechaReporte)}
                        </p>

                        <p class="mascota-descripcion">
                            ${escapar(m.descripcion || "Sin descripción")}
                        </p>

                        <div class="mascota-acciones">

                            <button
                                type="button"
                                data-accion="ver"
                                data-id="${m.idMascota}">
                                Ver detalles
                            </button>

                            <button
                                type="button"
                                data-accion="editar"
                                data-id="${m.idMascota}">
                                Editar
                            </button>

                            <button
                                type="button"
                                class="accion-eliminar"
                                data-accion="eliminar"
                                data-id="${m.idMascota}"
                                aria-label="Eliminar reporte">
                                ×
                            </button>

                        </div>

                    </div>

                </article>
            `;

        }).join("");

        // Mostrar el espacio alternativo cuando una imagen no carga.
        galeria.querySelectorAll(".mascota-foto").forEach(imagen => {

            imagen.addEventListener("error", () => {

                imagen.hidden = true;

                const alternativa = imagen.nextElementSibling;

                if (alternativa) {
                    alternativa.hidden = false;
                }
            });
        });
    }

    document.getElementById("contadorMascotas").textContent =
        `${resultados.length} resultados`;

    actualizarResumen();
}

archivoFotoMascota.addEventListener("change", () => {

    const archivo = archivoFotoMascota.files[0];

    if (!archivo) {
        nombreArchivoMascota.textContent =
            "Sin archivos seleccionados";

        actualizarVistaPreviaFotoMascota(
            null,
            campoFotoMascota.value
        );

        return;
    }

    if (archivo.size > 5 * 1024 * 1024) {

        mostrarMensaje(
            "La fotografía no puede superar los 5 MB."
        );

        archivoFotoMascota.value = "";

        nombreArchivoMascota.textContent =
            "Sin archivos seleccionados";

        actualizarVistaPreviaFotoMascota(
            null,
            campoFotoMascota.value
        );

        return;
    }

    const tiposPermitidos = [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    if (!tiposPermitidos.includes(archivo.type)) {

        mostrarMensaje(
            "Selecciona una imagen JPG, PNG o WEBP."
        );

        archivoFotoMascota.value = "";

        nombreArchivoMascota.textContent =
            "Sin archivos seleccionados";

        actualizarVistaPreviaFotoMascota(
            null,
            campoFotoMascota.value
        );

        return;
    }

    // Si se selecciona una fotografía nueva,
    // se cancela la eliminación pendiente.
    eliminarFotoPendiente = false;

    estadoEliminarFotoMascota.hidden = true;

    // Conservar la ruta anterior para que el servidor
    // pueda sustituir y limpiar correctamente el archivo.
    if (fotoOriginalMascota) {
        campoFotoMascota.value = fotoOriginalMascota;
    }

    btnEliminarFotoMascota.hidden = !fotoOriginalMascota;

    // Mostrar nombre del archivo.
    nombreArchivoMascota.textContent = archivo.name;

    mostrarMensaje("", false);

    // Mostrar vista previa.
    actualizarVistaPreviaFotoMascota(archivo);

});
btnEliminarFotoMascota.addEventListener("click", () => {

    if (!fotoOriginalMascota) return;

    eliminarFotoPendiente = true;

    campoFotoMascota.value = "";
    archivoFotoMascota.value = "";

    nombreArchivoMascota.textContent =
        "La fotografía se eliminará al guardar";

    actualizarVistaPreviaFotoMascota(null, "");

    btnEliminarFotoMascota.hidden = true;
    estadoEliminarFotoMascota.hidden = false;

});

campoFotoMascota.addEventListener("input", () => {

    if (!archivoFotoMascota.files.length) {

        actualizarVistaPreviaFotoMascota(
            null,
            campoFotoMascota.value
        );
    }
});

// ============================================
// LIMPIAR FORMULARIO
// ============================================

function limpiarFormulario() {

    formulario.reset();
    fotoOriginalMascota = "";
    eliminarFotoPendiente = false;

    btnEliminarFotoMascota.hidden = true;
    estadoEliminarFotoMascota.hidden = true;
    archivoFotoMascota.value = "";

    nombreArchivoMascota.textContent =
        "Sin archivos seleccionados";

    actualizarVistaPreviaFotoMascota(null, "");

    document.getElementById("mascotaId").value = "";

    document.getElementById("fechaMascota").value =
        obtenerFechaLocal();

    document.getElementById("tituloModal").textContent =
        "Nuevo reporte";

    document.getElementById("estadoMascota").value =
        "Perdida";

    mostrarMensaje("", false);

    fotoOriginalMascota = "";
    eliminarFotoPendiente = false;

    btnEliminarFotoMascota.hidden = true;
    estadoEliminarFotoMascota.hidden = true;
}

// ============================================
// EDITAR MASCOTA
// ============================================

function editarMascota(id) {

    const mascota = mascotas.find(
        m => m.idMascota === id
    );

    if (!mascota) return;

    limpiarFormulario();

    document.getElementById("tituloModal").textContent =
        "Editar reporte";

    document.getElementById("mascotaId").value =
        mascota.idMascota;

    document.getElementById("nombreMascota").value =
        mascota.nombre ?? "";

    selectUsuario.value =
        mascota.idUsuario ?? "";

    selectUbicacion.value =
        mascota.idUbicacion ?? "";

    document.getElementById("especieMascota").value =
        mascota.tipo;

    document.getElementById("razaMascota").value =
        mascota.raza ?? "";

    document.getElementById("colorMascota").value =
        mascota.color ?? "";

    document.getElementById("estadoMascota").value =
        mascota.estado;

    document.getElementById("fechaMascota").value =
        fechaParaInput(mascota.fechaReporte);

    /*
     * Se conserva la ruta física existente en el campo de texto.
     * No se borra ni se reemplaza automáticamente.
     */

    campoFotoMascota.value = mascota.foto ?? "";

    fotoOriginalMascota = String(mascota.foto ?? "").trim();
    eliminarFotoPendiente = false;

    btnEliminarFotoMascota.hidden = !fotoOriginalMascota;
    estadoEliminarFotoMascota.hidden = true;

    archivoFotoMascota.value = "";

    actualizarVistaPreviaFotoMascota(
        null,
        mascota.foto
    );

    document.getElementById("descripcionMascota").value =
        mascota.descripcion ?? "";

    modal.showModal();
}

// ============================================
// VER DETALLES
// ============================================

function verDetalles(id) {

    const mascota = mascotas.find(
        m => m.idMascota === id
    );

    if (!mascota) return;

    document.getElementById("detalleTitulo").textContent =
        mascota.nombre || "Mascota sin nombre";

    const campos = [
        ["Identificador", mascota.idMascota],
        ["Reportante", mascota.usuario],
        ["Especie", mascota.tipo],
        ["Raza", mascota.raza || "No especificada"],
        ["Color", mascota.color || "No especificado"],
        ["Estado", mascota.estado],
        ["Fecha del reporte", formatoFecha(mascota.fechaReporte)],
        ["Ubicación", mascota.ubicacion],
        ["Descripción", mascota.descripcion || "Sin descripción"],
        ["Fotografía", mascota.foto || "No registrada"]
    ];

    document.getElementById("contenidoDetalles").innerHTML =
        campos.map(([titulo, valor]) => `
            <div class="detalle-item">
                <span>${escapar(titulo)}</span>
                <p>${escapar(valor)}</p>
            </div>
        `).join("");

    modalDetalles.showModal();
}

// ============================================
// ELIMINAR MASCOTA
// ============================================

async function eliminarMascota(id) {

    const mascota = mascotas.find(
        m => m.idMascota === id
    );

    if (!mascota) return;

    const confirmar = await Modales.confirmar({
        titulo: "¿Eliminar el reporte?",
        mensaje: `Se eliminará el reporte de «${mascota.nombre || "esta mascota"}».`,
        textoConfirmar: "Eliminar reporte"
    });

    if (!confirmar) return;

    try {

        const respuesta = await solicitarAPI(`${API}/${id}`, {
            method: "DELETE"
        });

        await cargarMascotas();

        alert(
            respuesta?.mensaje ||
            "Reporte eliminado correctamente."
        );

    } catch (error) {

        alert(error.message);
    }
}

// ============================================
// CREAR O ACTUALIZAR MASCOTA
// ============================================


formulario.addEventListener("submit", async evento => {

    evento.preventDefault();

    if (!formulario.reportValidity()) return;

    const id = document.getElementById("mascotaId").value;

    const fecha = document.getElementById("fechaMascota").value;

    const archivoSeleccionado =
        archivoFotoMascota.files[0] || null;

    const registro = {

        idUsuario: selectUsuario.value
            ? Number(selectUsuario.value)
            : null,

        idUbicacion: selectUbicacion.value
            ? Number(selectUbicacion.value)
            : null,

        nombre: document.getElementById("nombreMascota")
            .value.trim() || null,

        tipo: document.getElementById("especieMascota").value,

        raza: document.getElementById("razaMascota")
            .value.trim() || null,

        color: document.getElementById("colorMascota")
            .value.trim() || null,

        descripcion: document.getElementById("descripcionMascota")
            .value.trim() || null,

        // Se conserva la ruta anterior si no se selecciona
        // una fotografía nueva.
        foto: eliminarFotoPendiente
            ? null
            : (campoFotoMascota.value.trim() || null),

        estado: document.getElementById("estadoMascota").value,

        fechaReporte: fecha
            ? `${fecha}T00:00:00`
            : null
    };

    if (!registro.tipo || !registro.estado) {

        mostrarMensaje(
            "Selecciona la especie y el estado del reporte."
        );

        return;
    }

    const botonGuardar = formulario.querySelector(
        'button[type="submit"]'
    );

    botonGuardar.disabled = true;
    botonGuardar.textContent = "Guardando...";

    let registroGuardado = false;

    try {

        const url = id
            ? `${API}/${id}`
            : API;

        const metodo = id
            ? "PUT"
            : "POST";

        // Primero se guarda el registro.
        const respuesta = await solicitarAPI(url, {
            method: metodo,
            body: JSON.stringify(registro)
        });

        registroGuardado = true;

        const idMascotaGuardada = id
            ? Number(id)
            : Number(respuesta?.idMascota);

        // Si seleccionó una imagen, se sube al endpoint específico.
        if (archivoSeleccionado) {

            if (!Number.isInteger(idMascotaGuardada) ||
                idMascotaGuardada <= 0) {

                throw new Error(
                    "El registro se guardó, pero no se pudo identificar para asociar la fotografía."
                );
            }

            const datosImagen = new FormData();

            datosImagen.append(
                "archivo",
                archivoSeleccionado
            );

            try {

                await solicitarAPI(
                    `${API}/${idMascotaGuardada}/foto`,
                    {
                        method: "POST",
                        body: datosImagen
                    }
                );

            } catch (errorFoto) {

                await cargarMascotas();

                modal.close();

                alert(
                    "El reporte se guardó, pero la fotografía no pudo subirse: " +
                    errorFoto.message
                );

                return;
            }
        }

        await cargarMascotas();

        modal.close();

        alert(
            respuesta?.mensaje ||
            (id
                ? "Reporte actualizado correctamente."
                : "Reporte registrado correctamente.")
        );

    } catch (error) {

        console.error(
            "Error al guardar el reporte:",
            error
        );

        if (registroGuardado) {

            await cargarMascotas().catch(console.error);

            modal.close();

            alert(
                "El reporte ya se guardó, pero hubo un problema al actualizar la galería. Recarga la página para comprobarlo."
            );

        } else {

            mostrarMensaje(error.message);
        }

    } finally {

        botonGuardar.disabled = false;
        botonGuardar.textContent = "Guardar reporte";
    }
});


// ============================================
// EVENTOS DE LOS MODALES
// ============================================

document.getElementById("btnNuevaMascota")
    .addEventListener("click", () => {

        limpiarFormulario();

        modal.showModal();
    });

document.getElementById("btnCerrar")
    .addEventListener("click", () => modal.close());

document.getElementById("btnCancelar")
    .addEventListener("click", () => modal.close());

document.getElementById("btnCerrarDetalle")
    .addEventListener("click", () => modalDetalles.close());

// ============================================
// BUSCADOR Y FILTROS
// ============================================

buscar.addEventListener("input", renderizarMascotas);

filtroEstado.addEventListener(
    "change",
    renderizarMascotas
);

filtroEspecie.addEventListener(
    "change",
    renderizarMascotas
);

document.getElementById("btnLimpiarFiltros")
    ?.addEventListener("click", () => {

        buscar.value = "";
        filtroEstado.value = "";
        filtroEspecie.value = "";

        renderizarMascotas();
    });

// ============================================
// ACCIONES DE LA GALERÍA
// ============================================

galeria.addEventListener("click", evento => {

    const boton = evento.target.closest(
        "button[data-accion]"
    );

    if (!boton) return;

    const id = Number(boton.dataset.id);

    switch (boton.dataset.accion) {

        case "ver":
            verDetalles(id);
            break;

        case "editar":
            editarMascota(id);
            break;

        case "eliminar":
            eliminarMascota(id);
            break;
    }
});

// ============================================
// INICIALIZACIÓN
// ============================================

async function inicializar() {

    try {

        await Promise.all([
            cargarCatalogos(),
            cargarMascotas()
        ]);

    } catch (error) {

        console.error(
            "Error al cargar mascotas:",
            error
        );

        galeria.innerHTML = `
            <div class="mascota-vacio">
                No fue posible cargar los reportes.
                Comprueba tu sesión y la conexión con el servidor.
            </div>
        `;

        document.getElementById("contadorMascotas").textContent =
            error.message;
    }
}

inicializar();

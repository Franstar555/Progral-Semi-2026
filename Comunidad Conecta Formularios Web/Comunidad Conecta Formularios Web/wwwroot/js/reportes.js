"use strict";

// API
const API_REPORTES = "/api/reportes";

// Elementos principales
const tablaReportes = document.getElementById("tablaReportes");
const modalReporte = document.getElementById("modalReporte");
const modalDetalles = document.getElementById("modalDetalles");
const formReporte = document.getElementById("formReporte");

const btnNuevoReporte = document.getElementById("btnNuevoReporte");
const btnCerrar = document.getElementById("btnCerrar");
const btnCancelar = document.getElementById("btnCancelar");
const btnCerrarDetalle = document.getElementById("btnCerrarDetalle");
const btnLimpiarFiltros = document.getElementById("btnLimpiarFiltros");

const buscarReporte = document.getElementById("buscarReporte");
const filtroCategoria = document.getElementById("filtroCategoria");
const filtroEstado = document.getElementById("filtroEstado");

const usuarioReporte = document.getElementById("usuarioReporte");
const categoriaReporte = document.getElementById("categoriaReporte");
const ubicacionReporte = document.getElementById("ubicacionReporte");
const fechaReporte = document.getElementById("fechaReporte");
const estadoReporte = document.getElementById("estadoReporte");
const descripcionReporte = document.getElementById("descripcionReporte");

const mensajeReporte = document.getElementById("mensajeReporte");
const tituloModal = document.getElementById("tituloModal");
const reporteId = document.getElementById("reporteId");

const totalReportes = document.getElementById("totalReportes");
const totalPendientes = document.getElementById("totalPendientes");
const totalResueltos = document.getElementById("totalResueltos");
const textoResultados = document.getElementById("textoResultados");
const contenidoDetalles = document.getElementById("contenidoDetalles");
const detalleTitulo = document.getElementById("detalleTitulo");

// Datos cargados desde SQL Server
let reportes = [];
let catalogos = {
    usuarios: [],
    categorias: [],
    ubicaciones: []
};

// --------------------------------------------------
// FUNCIONES GENERALES
// --------------------------------------------------

function escaparHTML(valor) {
    return String(valor ?? "").replace(/[&<>"']/g, caracter => {
        const equivalencias = {
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#039;"
        };

        return equivalencias[caracter];
    });
}

async function realizarPeticion(url, opciones = {}) {
    const respuesta = await fetch(url, {
        credentials: "same-origin",
        ...opciones,
        headers: {
            "Content-Type": "application/json",
            ...(opciones.headers || {})
        }
    });

    const tipoContenido = respuesta.headers.get("content-type") || "";
    let resultado = null;

    if (tipoContenido.includes("application/json")) {
        resultado = await respuesta.json();
    } else {
        resultado = await respuesta.text();
    }

    if (!respuesta.ok) {
        let mensaje = "Ocurrió un error al comunicarse con el servidor.";

        if (resultado && typeof resultado === "object") {
            mensaje =
                resultado.mensaje ||
                resultado.title ||
                mensaje;

            if (resultado.errors) {
                const errores = Object.values(resultado.errors)
                    .flat()
                    .join(" ");

                if (errores) {
                    mensaje += " " + errores;
                }
            }
        }

        if (respuesta.status === 401) {
            mensaje = "Tu sesión no está autenticada. Inicia sesión nuevamente.";
        } else if (respuesta.status === 403) {
            mensaje = "No tienes permisos para administrar los reportes.";
        }

        throw new Error(mensaje);
    }

    return resultado;
}

function formatearFecha(valor) {
    if (!valor) return "Sin fecha";

    const fecha = String(valor).substring(0, 10);
    const partes = fecha.split("-");

    if (partes.length !== 3) return fecha;

    return `${partes[2]}/${partes[1]}/${partes[0]}`;
}

function obtenerFechaActual() {
    const ahora = new Date();
    const anio = ahora.getFullYear();
    const mes = String(ahora.getMonth() + 1).padStart(2, "0");
    const dia = String(ahora.getDate()).padStart(2, "0");

    return `${anio}-${mes}-${dia}`;
}

function mostrarMensaje(mensaje, tipo = "error") {
    mensajeReporte.textContent = mensaje;
    mensajeReporte.className = `mensaje ${tipo}`;
}

function limpiarMensaje() {
    mensajeReporte.textContent = "";
    mensajeReporte.className = "mensaje";
}

function abrirModal(modal) {
    if (typeof modal.showModal === "function") {
        modal.showModal();
    } else {
        modal.setAttribute("open", "");
    }
}

function cerrarModal(modal) {
    if (typeof modal.close === "function") {
        modal.close();
    } else {
        modal.removeAttribute("open");
    }
}

// --------------------------------------------------
// CARGAR CATÁLOGOS
// --------------------------------------------------

async function cargarCatalogos() {
    catalogos = await realizarPeticion(
        `${API_REPORTES}/catalogos`
    );

    cargarSelect(
        usuarioReporte,
        catalogos.usuarios,
        "idUsuario",
        "nombreCompleto",
        "Selecciona un usuario"
    );

    cargarSelect(
        categoriaReporte,
        catalogos.categorias,
        "idCategoria",
        "nombre",
        "Selecciona una categoría"
    );

    cargarSelect(
        ubicacionReporte,
        catalogos.ubicaciones,
        "idUbicacion",
        "nombre",
        "Selecciona una ubicación"
    );

    cargarSelect(
        filtroCategoria,
        catalogos.categorias,
        "idCategoria",
        "nombre",
        "Todas las categorías"
    );
}

function cargarSelect(elemento, registros, propiedadId, propiedadTexto, textoInicial) {
    elemento.innerHTML = "";

    const opcionInicial = document.createElement("option");
    opcionInicial.value = "";
    opcionInicial.textContent = textoInicial;

    elemento.appendChild(opcionInicial);

    registros.forEach(registro => {
        const opcion = document.createElement("option");

        opcion.value = registro[propiedadId];
        opcion.textContent = registro[propiedadTexto];

        elemento.appendChild(opcion);
    });
}

// --------------------------------------------------
// OBTENER REPORTES
// --------------------------------------------------

async function cargarReportes() {
    try {
        reportes = await realizarPeticion(API_REPORTES);

        actualizarEstadisticas();
        aplicarFiltros();

    } catch (error) {
        console.error("Error al cargar reportes:", error);

        tablaReportes.innerHTML = `
            <tr>
                <td colspan="7" class="sin-resultados">
                    ${escaparHTML(error.message)}
                </td>
            </tr>
        `;

        actualizarEstadisticas();
    }
}

// --------------------------------------------------
// ESTADÍSTICAS
// --------------------------------------------------

function actualizarEstadisticas() {
    totalReportes.textContent = reportes.length;

    totalPendientes.textContent = reportes.filter(
        reporte => reporte.estado === "Pendiente"
    ).length;

    totalResueltos.textContent = reportes.filter(
        reporte => reporte.estado === "Resuelto"
    ).length;
}

// --------------------------------------------------
// TABLA
// --------------------------------------------------

function obtenerClaseEstado(estado) {
    const estados = {
        "Pendiente": "estado-pendiente",
        "En seguimiento": "estado-seguimiento",
        "Resuelto": "estado-resuelto"
    };

    return estados[estado] || "estado-pendiente";
}

function renderizarTabla(registros) {
    if (registros.length === 0) {
        tablaReportes.innerHTML = `
            <tr>
                <td colspan="7" class="sin-resultados">
                    No se encontraron reportes.
                </td>
            </tr>
        `;

        textoResultados.textContent = "Mostrando 0 registros";
        return;
    }

    tablaReportes.innerHTML = registros.map(reporte => `
        <tr>

            <td>
                <span class="folio-reporte">
                    #${reporte.idReporte}
                </span>
            </td>

            <td>
                ${escaparHTML(reporte.reportante)}
            </td>

            <td>
                ${escaparHTML(reporte.categoria)}
            </td>

            <td>
                ${escaparHTML(reporte.ubicacion)}
            </td>

            <td>
                ${formatearFecha(reporte.fecha)}
            </td>

            <td>
                <span class="estado ${obtenerClaseEstado(reporte.estado)}">
                    ${escaparHTML(reporte.estado)}
                </span>
            </td>

            <td>
                <div class="acciones">

                    <button
                        type="button"
                        class="btn-accion"
                        data-accion="ver"
                        data-id="${reporte.idReporte}"
                        title="Ver detalles"
                        aria-label="Ver detalles">
                        ◉
                    </button>

                    <button
                        type="button"
                        class="btn-accion"
                        data-accion="editar"
                        data-id="${reporte.idReporte}"
                        title="Editar"
                        aria-label="Editar">
                        ✎
                    </button>

                    <button
                        type="button"
                        class="btn-accion eliminar"
                        data-accion="eliminar"
                        data-id="${reporte.idReporte}"
                        title="Eliminar"
                        aria-label="Eliminar">
                        ×
                    </button>

                </div>
            </td>

        </tr>
    `).join("");

    textoResultados.textContent =
        `Mostrando ${registros.length} de ${reportes.length} registros`;
}

// --------------------------------------------------
// BÚSQUEDA Y FILTROS
// --------------------------------------------------

function aplicarFiltros() {
    const texto = buscarReporte.value.trim().toLowerCase();
    const categoria = filtroCategoria.value;
    const estado = filtroEstado.value;

    const resultados = reportes.filter(reporte => {
        const coincideTexto =
            String(reporte.idReporte).includes(texto) ||
            (reporte.reportante || "").toLowerCase().includes(texto) ||
            (reporte.categoria || "").toLowerCase().includes(texto) ||
            (reporte.ubicacion || "").toLowerCase().includes(texto) ||
            (reporte.descripcion || "").toLowerCase().includes(texto);

        const coincideCategoria =
            !categoria ||
            String(reporte.idCategoria) === categoria;

        const coincideEstado =
            !estado ||
            reporte.estado === estado;

        return coincideTexto && coincideCategoria && coincideEstado;
    });

    renderizarTabla(resultados);
}

buscarReporte.addEventListener("input", aplicarFiltros);
filtroCategoria.addEventListener("change", aplicarFiltros);
filtroEstado.addEventListener("change", aplicarFiltros);

btnLimpiarFiltros.addEventListener("click", () => {
    buscarReporte.value = "";
    filtroCategoria.value = "";
    filtroEstado.value = "";

    aplicarFiltros();
});

// --------------------------------------------------
// NUEVO REPORTE
// --------------------------------------------------

function prepararNuevoReporte() {
    formReporte.reset();

    reporteId.value = "";
    tituloModal.textContent = "Nuevo reporte";
    estadoReporte.value = "Pendiente";
    fechaReporte.value = obtenerFechaActual();

    limpiarMensaje();
    abrirModal(modalReporte);
}

btnNuevoReporte.addEventListener("click", prepararNuevoReporte);

// --------------------------------------------------
// EDITAR REPORTE
// --------------------------------------------------

function prepararEdicion(id) {
    const reporte = reportes.find(
        r => r.idReporte === Number(id)
    );

    if (!reporte) {
        alert("No se encontró el reporte seleccionado.");
        return;
    }

    formReporte.reset();

    reporteId.value = reporte.idReporte;
    tituloModal.textContent = "Editar reporte";

    usuarioReporte.value = reporte.idUsuario ?? "";
    categoriaReporte.value = reporte.idCategoria ?? "";
    ubicacionReporte.value = reporte.idUbicacion ?? "";

    fechaReporte.value = reporte.fecha
        ? String(reporte.fecha).substring(0, 10)
        : obtenerFechaActual();

    estadoReporte.value = reporte.estado || "Pendiente";
    descripcionReporte.value = reporte.descripcion || "";

    limpiarMensaje();
    abrirModal(modalReporte);
}

// --------------------------------------------------
// GUARDAR REPORTE
// --------------------------------------------------

formReporte.addEventListener("submit", async event => {
    event.preventDefault();

    limpiarMensaje();

    const id = reporteId.value;

    const datos = {
        idUsuario: Number(usuarioReporte.value),
        idCategoria: Number(categoriaReporte.value),
        idUbicacion: Number(ubicacionReporte.value),
        descripcion: descripcionReporte.value.trim(),
        estado: estadoReporte.value,
        fecha: fechaReporte.value
            ? `${fechaReporte.value}T00:00:00`
            : null
    };

    if (
        !datos.idUsuario ||
        !datos.idCategoria ||
        !datos.idUbicacion
    ) {
        mostrarMensaje("Selecciona el reportante, la categoría y la ubicación.");
        return;
    }

    if (!datos.descripcion) {
        mostrarMensaje("La descripción es obligatoria.");
        return;
    }

    if (datos.descripcion.length > 500) {
        mostrarMensaje("La descripción no puede superar los 500 caracteres.");
        return;
    }

    if (!datos.fecha) {
        mostrarMensaje("Selecciona la fecha del reporte.");
        return;
    }

    const botonGuardar = formReporte.querySelector(
        'button[type="submit"]'
    );

    botonGuardar.disabled = true;

    try {
        if (id) {
            await realizarPeticion(`${API_REPORTES}/${id}`, {
                method: "PUT",
                body: JSON.stringify(datos)
            });
        } else {
            await realizarPeticion(API_REPORTES, {
                method: "POST",
                body: JSON.stringify(datos)
            });
        }

        cerrarModal(modalReporte);

        await cargarReportes();

    } catch (error) {
        console.error("Error al guardar reporte:", error);
        mostrarMensaje(error.message);

    } finally {
        botonGuardar.disabled = false;
    }
});

// --------------------------------------------------
// VER DETALLES
// --------------------------------------------------

function verDetalles(id) {
    const reporte = reportes.find(
        r => r.idReporte === Number(id)
    );

    if (!reporte) {
        alert("No se encontró el reporte seleccionado.");
        return;
    }

    detalleTitulo.textContent = `Reporte #${reporte.idReporte}`;

    contenidoDetalles.innerHTML = `
        <p>
            <strong>Reportante:</strong>
            ${escaparHTML(reporte.reportante)}
        </p>

        <p>
            <strong>Categoría:</strong>
            ${escaparHTML(reporte.categoria)}
        </p>

        <p>
            <strong>Ubicación:</strong>
            ${escaparHTML(reporte.ubicacion)}
        </p>

        <p>
            <strong>Fecha:</strong>
            ${formatearFecha(reporte.fecha)}
        </p>

        <p>
            <strong>Estado:</strong>
            ${escaparHTML(reporte.estado)}
        </p>

        <p>
            <strong>Fecha de resolución:</strong>
            ${reporte.fechaResolucion
                ? formatearFecha(reporte.fechaResolucion)
                : "Pendiente (se registra al marcar el reporte como Resuelto)"}
        </p>

        <p>
            <strong>Descripción:</strong>
        </p>

        <p>
            ${escaparHTML(reporte.descripcion)}
        </p>
    `;

    abrirModal(modalDetalles);
}

// --------------------------------------------------
// ELIMINAR REPORTE
// --------------------------------------------------

async function eliminarReporte(id) {
    const reporte = reportes.find(
        r => r.idReporte === Number(id)
    );

    if (!reporte) {
        alert("No se encontró el reporte seleccionado.");
        return;
    }

    const confirmar = await Modales.confirmar({
        titulo: "¿Eliminar el reporte?",
        mensaje: `Se eliminará el reporte #${id}. Esta acción no se puede deshacer.`,
        textoConfirmar: "Eliminar reporte"
    });

    if (!confirmar) return;

    try {
        await realizarPeticion(`${API_REPORTES}/${id}`, {
            method: "DELETE"
        });

        await cargarReportes();

    } catch (error) {
        console.error("Error al eliminar reporte:", error);
        alert(error.message);
    }
}

// --------------------------------------------------
// EVENTOS DE LA TABLA
// --------------------------------------------------

tablaReportes.addEventListener("click", event => {
    const boton = event.target.closest("button[data-accion]");

    if (!boton) return;

    const accion = boton.dataset.accion;
    const id = boton.dataset.id;

    if (accion === "ver") {
        verDetalles(id);
    }

    if (accion === "editar") {
        prepararEdicion(id);
    }

    if (accion === "eliminar") {
        eliminarReporte(id);
    }
});

// --------------------------------------------------
// CERRAR MODALES
// --------------------------------------------------

btnCerrar.addEventListener("click", () => {
    cerrarModal(modalReporte);
});

btnCancelar.addEventListener("click", () => {
    cerrarModal(modalReporte);
});

btnCerrarDetalle.addEventListener("click", () => {
    cerrarModal(modalDetalles);
});

// --------------------------------------------------
// INICIALIZACIÓN
// --------------------------------------------------

async function inicializarReportes() {
    try {
        await cargarCatalogos();
        await cargarReportes();

    } catch (error) {
        console.error("Error al inicializar reportes:", error);

        tablaReportes.innerHTML = `
            <tr>
                <td colspan="7" class="sin-resultados">
                    ${escaparHTML(error.message)}
                </td>
            </tr>
        `;
    }
}
inicializarReportes();
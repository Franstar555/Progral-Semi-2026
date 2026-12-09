"use strict";

// API
const API_ACTIVIDADES = "/api/actividades";

// Elementos principales
const tablaActividades = document.getElementById("tablaActividades");
const modalActividad = document.getElementById("modalActividad");
const modalDetalles = document.getElementById("modalDetalles");
const formActividad = document.getElementById("formActividad");

const btnNuevaActividad = document.getElementById("btnNuevaActividad");
const btnCerrar = document.getElementById("btnCerrar");
const btnCancelar = document.getElementById("btnCancelar");
const btnCerrarDetalle = document.getElementById("btnCerrarDetalle");
const btnLimpiarFiltros = document.getElementById("btnLimpiarFiltros");

const buscarActividad = document.getElementById("buscarActividad");
const filtroEstado = document.getElementById("filtroEstado");

const tituloActividad = document.getElementById("tituloActividad");
const usuarioActividad = document.getElementById("usuarioActividad");
const descripcionActividad = document.getElementById("descripcionActividad");
const fechaActividad = document.getElementById("fechaActividad");
const horaActividad = document.getElementById("horaActividad");
const lugarActividad = document.getElementById("lugarActividad");
const cuposActividad = document.getElementById("cuposActividad");
const estadoActividad = document.getElementById("estadoActividad");

const mensajeActividad = document.getElementById("mensajeActividad");
const tituloModal = document.getElementById("tituloModal");
const actividadId = document.getElementById("actividadId");

const totalActividades = document.getElementById("totalActividades");
const actividadesProgramadas = document.getElementById("actividadesProgramadas");
const actividadesFinalizadas = document.getElementById("actividadesFinalizadas");

const textoResultados = document.getElementById("textoResultados");
const contenidoDetalles = document.getElementById("contenidoDetalles");
const detalleTitulo = document.getElementById("detalleTitulo");

// Participantes y asistencia
const modalParticipantes = document.getElementById("modalParticipantes");
const tablaParticipantes = document.getElementById("tablaParticipantes");
const tituloParticipantes = document.getElementById("tituloParticipantes");
const resumenParticipantes = document.getElementById("resumenParticipantes");
const mensajeParticipantes = document.getElementById("mensajeParticipantes");
const btnCerrarParticipantes = document.getElementById("btnCerrarParticipantes");

const ESTADO_INSCRITO = "Inscrito";
const ESTADO_ASISTIO = "Asistió";
const ESTADO_CANCELADO = "Cancelado";

// Datos procedentes de SQL Server
let actividades = [];
let actividadParticipantesId = null;

let catalogos = {
    usuarios: [],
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

    const tipoContenido =
        respuesta.headers.get("content-type") || "";

    let resultado = null;

    if (tipoContenido.includes("application/json")) {
        resultado = await respuesta.json();
    } else {
        resultado = await respuesta.text();
    }

    if (!respuesta.ok) {
        let mensaje =
            "Ocurrió un error al comunicarse con el servidor.";

        if (resultado && typeof resultado === "object") {
            mensaje =
                resultado.mensaje ||
                resultado.title ||
                mensaje;

            if (resultado.errores && typeof resultado.errores === "object") {
                const errores = [...new Set(
                    Object.values(resultado.errores).flat().filter(Boolean)
                )];

                if (errores.length > 1) {
                    mensaje = errores.join(" ");
                }
            } else if (resultado.errors) {
                const errores = Object.values(resultado.errors)
                    .flat()
                    .join(" ");

                if (errores) {
                    mensaje += " " + errores;
                }
            }
        }

        if (respuesta.status === 401) {
            mensaje =
                "Tu sesión no está autenticada. Inicia sesión nuevamente.";
        } else if (respuesta.status === 403) {
            mensaje =
                "No tienes permisos para administrar las actividades.";
        }

        throw new Error(mensaje);
    }

    return resultado;
}

function formatearFecha(fecha) {
    if (!fecha) return "Sin fecha";

    const partes = String(fecha).substring(0, 10).split("-");

    if (partes.length !== 3) {
        return String(fecha);
    }

    return `${partes[2]}/${partes[1]}/${partes[0]}`;
}

function formatearHora(hora) {
    if (!hora) return "Sin hora";

    return String(hora).substring(0, 5);
}

function obtenerFechaActual() {
    const ahora = new Date();

    const anio = ahora.getFullYear();
    const mes = String(ahora.getMonth() + 1).padStart(2, "0");
    const dia = String(ahora.getDate()).padStart(2, "0");

    return `${anio}-${mes}-${dia}`;
}

function mostrarMensaje(mensaje, tipo = "error") {
    mensajeActividad.textContent = mensaje;
    mensajeActividad.className = `mensaje ${tipo}`;
}

function limpiarMensaje() {
    mensajeActividad.textContent = "";
    mensajeActividad.className = "mensaje";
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
        `${API_ACTIVIDADES}/catalogos`
    );

    cargarSelect(
        usuarioActividad,
        catalogos.usuarios,
        "idUsuario",
        "nombreCompleto",
        "Selecciona un usuario"
    );

    cargarSelect(
        lugarActividad,
        catalogos.ubicaciones,
        "idUbicacion",
        "nombre",
        "Selecciona una ubicación"
    );
}

function cargarSelect(
    elemento,
    registros,
    propiedadId,
    propiedadTexto,
    textoInicial
) {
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
// OBTENER ACTIVIDADES
// --------------------------------------------------

async function cargarActividades() {
    try {
        actividades = await realizarPeticion(API_ACTIVIDADES);

        actualizarEstadisticas();
        aplicarFiltros();

    } catch (error) {
        console.error("Error al cargar actividades:", error);

        tablaActividades.innerHTML = `
            <tr>
                <td colspan="8" class="sin-resultados">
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
    totalActividades.textContent = actividades.length;

    actividadesProgramadas.textContent =
        actividades.filter(
            actividad => actividad.estado === "Programada"
        ).length;

    actividadesFinalizadas.textContent =
        actividades.filter(
            actividad => actividad.estado === "Finalizada"
        ).length;
}

// --------------------------------------------------
// ESTADOS
// --------------------------------------------------

function obtenerClaseEstado(estado) {
    const estados = {
        "Programada": "estado-programada",
        "En curso": "estado-en-curso",
        "Finalizada": "estado-finalizada",
        "Cancelada": "estado-cancelada"
    };

    return estados[estado] || "estado-programada";
}

// --------------------------------------------------
// TABLA
// --------------------------------------------------

function renderizarTabla(registros) {
    if (registros.length === 0) {
        tablaActividades.innerHTML = `
            <tr>
                <td colspan="8" class="sin-resultados">
                    No se encontraron actividades.
                </td>
            </tr>
        `;

        textoResultados.textContent = "Mostrando 0 registros";
        return;
    }

    tablaActividades.innerHTML = registros.map(actividad => {
        const tieneParticipantes =
            actividad.participantesRegistrados > 0;

        return `
            <tr>

                <td>
                    <div class="nombre-registro">

                        <div class="registro-icono">
                            ▦
                        </div>

                        <div>
                            <strong>
                                ${escaparHTML(actividad.titulo)}
                            </strong>

                            <small>
                                #${actividad.idActividad}
                            </small>
                        </div>

                    </div>
                </td>

                <td>
                    ${escaparHTML(actividad.organizador)}
                </td>

                <td>
                    ${formatearFecha(actividad.fecha)}
                </td>

                <td>
                    ${formatearHora(actividad.hora)}
                </td>

                <td>
                    ${escaparHTML(actividad.ubicacion)}
                </td>

                <td>
                    <span class="cupos-actividad">
                        ${escaparHTML(actividad.participantesRegistrados)}
                        / ${escaparHTML(actividad.cupos)}

                        <small>
                            ${escaparHTML(actividad.cuposDisponibles)} disponibles<br>
                            ${escaparHTML(actividad.asistencias ?? 0)} asistencias
                        </small>
                    </span>
                </td>

                <td>
                    <span class="estado ${obtenerClaseEstado(actividad.estado)}">
                        ${escaparHTML(actividad.estado)}
                    </span>
                </td>

                <td>
                    <div class="acciones">

                        <button
                            type="button"
                            class="btn-accion"
                            data-accion="ver"
                            data-id="${actividad.idActividad}"
                            title="Ver detalles"
                            aria-label="Ver detalles">
                            ◉
                        </button>

                        <button
                            type="button"
                            class="btn-accion"
                            data-accion="participantes"
                            data-id="${actividad.idActividad}"
                            title="Participantes y asistencia"
                            aria-label="Participantes y asistencia">
                            ☷
                        </button>

                        <button
                            type="button"
                            class="btn-accion"
                            data-accion="editar"
                            data-id="${actividad.idActividad}"
                            title="Editar"
                            aria-label="Editar">
                            ✎
                        </button>

                        <button
                            type="button"
                            class="btn-accion eliminar"
                            data-accion="eliminar"
                            data-id="${actividad.idActividad}"
                            title="${tieneParticipantes
                ? "No se puede eliminar: tiene participantes registrados"
                : "Eliminar"}"
                            aria-label="Eliminar">
                            ×
                        </button>

                    </div>
                </td>

            </tr>
        `;
    }).join("");

    textoResultados.textContent =
        `Mostrando ${registros.length} de ${actividades.length} registros`;
}

// --------------------------------------------------
// BÚSQUEDA Y FILTROS
// --------------------------------------------------

function aplicarFiltros() {
    const texto = buscarActividad.value.trim().toLowerCase();
    const estado = filtroEstado.value;

    const resultados = actividades.filter(actividad => {
        const coincideTexto =
            String(actividad.idActividad).includes(texto) ||
            (actividad.titulo || "").toLowerCase().includes(texto) ||
            (actividad.organizador || "").toLowerCase().includes(texto) ||
            (actividad.ubicacion || "").toLowerCase().includes(texto) ||
            (actividad.descripcion || "").toLowerCase().includes(texto);

        const coincideEstado =
            !estado || actividad.estado === estado;

        return coincideTexto && coincideEstado;
    });

    renderizarTabla(resultados);
}

buscarActividad.addEventListener("input", aplicarFiltros);
filtroEstado.addEventListener("change", aplicarFiltros);

btnLimpiarFiltros.addEventListener("click", () => {
    buscarActividad.value = "";
    filtroEstado.value = "";

    aplicarFiltros();
});

// --------------------------------------------------
// NUEVA ACTIVIDAD
// --------------------------------------------------

function prepararNuevaActividad() {
    formActividad.reset();

    actividadId.value = "";
    tituloModal.textContent = "Nueva actividad";

    fechaActividad.value = obtenerFechaActual();
    estadoActividad.value = "Programada";

    cuposActividad.value = "";
    cuposActividad.min = "1";

    limpiarMensaje();
    abrirModal(modalActividad);
}

btnNuevaActividad.addEventListener(
    "click",
    prepararNuevaActividad
);

// --------------------------------------------------
// EDITAR ACTIVIDAD
// --------------------------------------------------

function prepararEdicion(id) {
    const actividad = actividades.find(
        a => a.idActividad === Number(id)
    );

    if (!actividad) {
        alert("No se encontró la actividad seleccionada.");
        return;
    }

    formActividad.reset();

    actividadId.value = actividad.idActividad;
    tituloModal.textContent = "Editar actividad";

    tituloActividad.value = actividad.titulo || "";
    usuarioActividad.value = actividad.idUsuario ?? "";
    descripcionActividad.value = actividad.descripcion || "";

    fechaActividad.value = actividad.fecha || "";
    horaActividad.value = formatearHora(actividad.hora);

    lugarActividad.value = actividad.idUbicacion ?? "";

    cuposActividad.value = actividad.cupos;
    cuposActividad.min =
        Math.max(1, actividad.participantesRegistrados);

    estadoActividad.value = actividad.estado || "Programada";

    limpiarMensaje();
    abrirModal(modalActividad);
}

// --------------------------------------------------
// GUARDAR ACTIVIDAD
// --------------------------------------------------

formActividad.addEventListener("submit", async event => {
    event.preventDefault();

    limpiarMensaje();

    const id = actividadId.value;

    const datos = {
        titulo: tituloActividad.value.trim(),
        idUsuario: Number(usuarioActividad.value),
        descripcion: descripcionActividad.value.trim(),
        fecha: fechaActividad.value,
        hora: horaActividad.value
            ? `${horaActividad.value}:00`
            : null,
        idUbicacion: Number(lugarActividad.value),
        cupos: Number(cuposActividad.value),
        estado: estadoActividad.value
    };

    if (!datos.titulo) {
        mostrarMensaje("El título de la actividad es obligatorio.");
        return;
    }

    if (!datos.idUsuario) {
        mostrarMensaje("Selecciona un organizador.");
        return;
    }

    if (!datos.descripcion) {
        mostrarMensaje("La descripción es obligatoria.");
        return;
    }

    if (!datos.fecha) {
        mostrarMensaje("Selecciona la fecha de la actividad.");
        return;
    }

    if (!datos.hora) {
        mostrarMensaje("Selecciona la hora de la actividad.");
        return;
    }

    if (!datos.idUbicacion) {
        mostrarMensaje("Selecciona una ubicación.");
        return;
    }

    if (!Number.isInteger(datos.cupos) || datos.cupos <= 0) {
        mostrarMensaje("Los cupos deben ser un número entero mayor que cero.");
        return;
    }

    if (!datos.estado) {
        mostrarMensaje("Selecciona un estado.");
        return;
    }

    const botonGuardar = formActividad.querySelector(
        'button[type="submit"]'
    );

    botonGuardar.disabled = true;

    try {
        if (id) {
            await realizarPeticion(
                `${API_ACTIVIDADES}/${id}`,
                {
                    method: "PUT",
                    body: JSON.stringify(datos)
                }
            );
        } else {
            await realizarPeticion(
                API_ACTIVIDADES,
                {
                    method: "POST",
                    body: JSON.stringify(datos)
                }
            );
        }

        cerrarModal(modalActividad);

        await cargarActividades();

    } catch (error) {
        console.error("Error al guardar actividad:", error);
        mostrarMensaje(error.message);

    } finally {
        botonGuardar.disabled = false;
    }
});

// --------------------------------------------------
// VER DETALLES
// --------------------------------------------------

function verDetalles(id) {
    const actividad = actividades.find(
        a => a.idActividad === Number(id)
    );

    if (!actividad) {
        alert("No se encontró la actividad seleccionada.");
        return;
    }

    detalleTitulo.textContent = actividad.titulo;

    contenidoDetalles.innerHTML = `
        <p>
            <strong>Folio:</strong>
            #${actividad.idActividad}
        </p>

        <p>
            <strong>Organizador:</strong>
            ${escaparHTML(actividad.organizador)}
        </p>

        <p>
            <strong>Descripción:</strong>
            ${escaparHTML(actividad.descripcion)}
        </p>

        <p>
            <strong>Fecha:</strong>
            ${formatearFecha(actividad.fecha)}
        </p>

        <p>
            <strong>Hora:</strong>
            ${formatearHora(actividad.hora)}
        </p>

        <p>
            <strong>Lugar:</strong>
            ${escaparHTML(actividad.ubicacion)}
        </p>

        <p>
            <strong>Cupos totales:</strong>
            ${actividad.cupos}
        </p>

        <p>
            <strong>Participantes registrados:</strong>
            ${actividad.participantesRegistrados}
        </p>

        <p>
            <strong>Cupos disponibles:</strong>
            ${escaparHTML(actividad.cuposDisponibles)}
        </p>

        <p>
            <strong>Asistencias registradas:</strong>
            ${escaparHTML(actividad.asistencias ?? 0)}
        </p>

        <p>
            <strong>Estado:</strong>
            ${escaparHTML(actividad.estado)}
        </p>
    `;

    abrirModal(modalDetalles);
}

// --------------------------------------------------
// ELIMINAR ACTIVIDAD
// --------------------------------------------------

async function eliminarActividad(id) {
    const actividad = actividades.find(
        a => a.idActividad === Number(id)
    );

    if (!actividad) {
        alert("No se encontró la actividad seleccionada.");
        return;
    }

    if (actividad.participantesRegistrados > 0) {
        alert(
            `No se puede eliminar esta actividad porque tiene ${actividad.participantesRegistrados} participante(s) registrado(s).`
        );

        return;
    }

    const confirmar = await Modales.confirmar({
        titulo: "¿Eliminar la actividad?",
        mensaje: `Se eliminará «${actividad.titulo}». Esta acción no se puede deshacer.`,
        textoConfirmar: "Eliminar actividad"
    });

    if (!confirmar) return;

    try {
        await realizarPeticion(
            `${API_ACTIVIDADES}/${id}`,
            {
                method: "DELETE"
            }
        );

        await cargarActividades();

    } catch (error) {
        console.error("Error al eliminar actividad:", error);
        alert(error.message);
    }
}

// --------------------------------------------------
// EVENTOS DE LA TABLA
// --------------------------------------------------

tablaActividades.addEventListener("click", event => {
    const boton = event.target.closest(
        "button[data-accion]"
    );

    if (!boton) return;

    const accion = boton.dataset.accion;
    const id = boton.dataset.id;

    if (accion === "ver") {
        verDetalles(id);
    }

    if (accion === "participantes") {
        abrirParticipantes(id);
    }

    if (accion === "editar") {
        prepararEdicion(id);
    }

    if (accion === "eliminar") {
        eliminarActividad(id);
    }
});

// --------------------------------------------------
// CERRAR MODALES
// --------------------------------------------------

btnCerrar.addEventListener("click", () => {
    cerrarModal(modalActividad);
});

btnCancelar.addEventListener("click", () => {
    cerrarModal(modalActividad);
});

btnCerrarDetalle.addEventListener("click", () => {
    cerrarModal(modalDetalles);
});

btnCerrarParticipantes.addEventListener("click", () => {
    cerrarModal(modalParticipantes);
});

// --------------------------------------------------
// PARTICIPANTES Y ASISTENCIA
// --------------------------------------------------

function mostrarMensajeParticipantes(mensaje, tipo = "error") {
    mensajeParticipantes.textContent = mensaje;
    mensajeParticipantes.className = `mensaje ${tipo}`;
}

function claseParticipacion(estado) {
    if (estado === ESTADO_ASISTIO) return "estado-finalizada";
    if (estado === ESTADO_CANCELADO) return "estado-cancelada";
    return "estado-en-curso";
}

function botonParticipacion(participante, estado, simbolo, titulo) {
    return `
        <button
            type="button"
            class="btn-accion"
            data-participacion="${escaparHTML(participante.idParticipacion)}"
            data-estado="${escaparHTML(estado)}"
            title="${escaparHTML(titulo)}"
            aria-label="${escaparHTML(titulo)}">
            ${simbolo}
        </button>
    `;
}

function renderizarParticipantes(datos) {
    const actividad = datos?.actividad || {};
    const participantes = Array.isArray(datos?.participantes)
        ? datos.participantes
        : [];

    const inscritos = participantes.filter(p => p.estado === ESTADO_INSCRITO).length;
    const asistencias = participantes.filter(p => p.estado === ESTADO_ASISTIO).length;
    const cancelados = participantes.filter(p => p.estado === ESTADO_CANCELADO).length;
    const ocupados = inscritos + asistencias;

    tituloParticipantes.textContent = actividad.titulo || "Participantes";

    resumenParticipantes.textContent =
        `${formatearFecha(actividad.fecha)} · ${actividad.estado || "Sin estado"} · ` +
        `${ocupados} de ${actividad.cupos ?? 0} cupos ocupados · ` +
        `${asistencias} asistencia(s) · ${cancelados} cancelación(es)`;

    if (participantes.length === 0) {
        tablaParticipantes.innerHTML = `
            <tr>
                <td colspan="5" class="sin-resultados">
                    Todavía no hay ciudadanos inscritos en esta actividad.
                </td>
            </tr>
        `;
        return;
    }

    tablaParticipantes.innerHTML = participantes.map(p => {
        const acciones = [];

        if (p.estado !== ESTADO_ASISTIO) {
            acciones.push(botonParticipacion(p, ESTADO_ASISTIO, "✓", "Registrar asistencia"));
        }

        if (p.estado !== ESTADO_INSCRITO) {
            acciones.push(botonParticipacion(p, ESTADO_INSCRITO, "↺", "Volver a Inscrito"));
        }

        if (p.estado !== ESTADO_CANCELADO) {
            acciones.push(botonParticipacion(p, ESTADO_CANCELADO, "×", "Cancelar inscripción"));
        }

        return `
            <tr>
                <td>
                    <strong>${escaparHTML(p.nombreCompleto)}</strong>
                    <small class="dato-secundario">${escaparHTML(p.correo || "Sin correo")}</small>
                </td>
                <td>${escaparHTML(p.departamento || "Sin departamento")}</td>
                <td>${formatearFecha(p.fechaRegistro)}</td>
                <td>
                    <span class="estado ${claseParticipacion(p.estado)}">
                        ${escaparHTML(p.estado)}
                    </span>
                </td>
                <td>
                    <div class="acciones">${acciones.join("")}</div>
                </td>
            </tr>
        `;
    }).join("");
}

async function cargarParticipantes(id) {
    tablaParticipantes.innerHTML = `
        <tr>
            <td colspan="5" class="sin-resultados">Cargando participantes...</td>
        </tr>
    `;

    const datos = await realizarPeticion(
        `${API_ACTIVIDADES}/${id}/participantes`
    );

    renderizarParticipantes(datos);
}

async function abrirParticipantes(id) {
    actividadParticipantesId = Number(id);
    mostrarMensajeParticipantes("", "");
    resumenParticipantes.textContent = "";
    abrirModal(modalParticipantes);

    try {
        await cargarParticipantes(actividadParticipantesId);
    } catch (error) {
        console.error("Error al cargar participantes:", error);
        tablaParticipantes.innerHTML = `
            <tr>
                <td colspan="5" class="sin-resultados">
                    ${escaparHTML(error.message)}
                </td>
            </tr>
        `;
    }
}

tablaParticipantes.addEventListener("click", async event => {
    const boton = event.target.closest("button[data-participacion]");

    if (!boton || !actividadParticipantesId) return;

    const estado = boton.dataset.estado;

    if (estado === ESTADO_CANCELADO &&
        !(await Modales.confirmar({
            titulo: "¿Cancelar esta inscripción?",
            mensaje: "El cupo quedará libre.",
            textoConfirmar: "Cancelar inscripción",
            textoCancelar: "Volver"
        }))) {
        return;
    }

    boton.disabled = true;

    try {
        const resultado = await realizarPeticion(
            `${API_ACTIVIDADES}/${actividadParticipantesId}/participantes/${boton.dataset.participacion}`,
            {
                method: "PUT",
                body: JSON.stringify({ estado })
            }
        );

        await Promise.all([
            cargarParticipantes(actividadParticipantesId),
            cargarActividades()
        ]);

        mostrarMensajeParticipantes(
            resultado?.mensaje || "Participación actualizada.",
            "exito"
        );

    } catch (error) {
        console.error("Error al actualizar la participación:", error);
        mostrarMensajeParticipantes(error.message, "error");
        boton.disabled = false;
    }
});

// --------------------------------------------------
// INICIALIZACIÓN
// --------------------------------------------------

async function inicializarActividades() {
    try {
        await cargarCatalogos();
        await cargarActividades();

    } catch (error) {
        console.error(
            "Error al inicializar actividades:",
            error
        );

        tablaActividades.innerHTML = `
            <tr>
                <td colspan="8" class="sin-resultados">
                    ${escaparHTML(error.message)}
                </td>
            </tr>
        `;
    }
}

inicializarActividades();
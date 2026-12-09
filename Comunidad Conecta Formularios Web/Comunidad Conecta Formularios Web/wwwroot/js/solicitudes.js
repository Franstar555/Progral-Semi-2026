"use strict";

// ============================================
// ELEMENTOS DEL DOCUMENTO
// ============================================

const tabla = document.getElementById("tablaSolicitudes");
const buscar = document.getElementById("buscarSolicitud");

const filtroEstado = document.getElementById("filtroEstado");
const filtroPrioridad = document.getElementById("filtroPrioridad");

const modal = document.getElementById("modalSolicitud");
const modalDetalles = document.getElementById("modalDetalles");
const formulario = document.getElementById("formSolicitud");

const mensajeFormulario = document.getElementById("mensajeSolicitud");

const selectUsuario = document.getElementById("solicitante");
const selectCategoria = document.getElementById("categoriaSolicitud");
const selectDepartamento = document.getElementById("departamentoSolicitud");
const selectUbicacion = document.getElementById("ubicacionSolicitud");

const selectPrioridad = document.getElementById("prioridadSolicitud");
const selectEstado = document.getElementById("estadoSolicitud");
const ayudaEstado = document.getElementById("ayudaEstadoSolicitud");
const campoFecha = document.getElementById("fechaSolicitud");

const API = "/api/solicitudes";

// Reglas espejo de SolicitudesController: el servidor las vuelve a validar.
const ESTADOS_NUEVA = ["Pendiente", "Activa"];
const ESTADOS_SIN_AYUDA = ["Pendiente", "Activa", "Resuelta", "Cancelada"];
const PRIORIDADES = ["Alta", "Media", "Baja"];

let solicitudes = [];

let catalogos = {
    usuarios: [],
    categorias: [],
    departamentos: [],
    ubicaciones: []
};

// ============================================
// COMUNICACIÓN CON LA API
// ============================================

function obtenerMensajeError(datos, estadoHttp) {

    const errores = datos?.errores && typeof datos.errores === "object"
        ? Object.values(datos.errores).flat().filter(Boolean)
        : [];

    if (errores.length > 1) {
        return [...new Set(errores)].join(" ");
    }

    return datos?.mensaje ||
        errores[0] ||
        datos?.title ||
        `Error HTTP ${estadoHttp}`;
}

async function solicitarAPI(url, opciones = {}) {

    const configuracion = {
        ...opciones,
        credentials: "same-origin",
        cache: "no-store",
        headers: {
            Accept: "application/json",
            ...(opciones.body
                ? { "Content-Type": "application/json" }
                : {}),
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
        throw new Error(obtenerMensajeError(datos, respuesta.status));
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

function normalizarTexto(texto) {
    return String(texto ?? "")
        .normalize("NFD")
        .replace(/[̀-ͯ]/g, "")
        .trim()
        .toLocaleLowerCase("es");
}

function mismoTexto(a, b) {
    return normalizarTexto(a) === normalizarTexto(b);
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

function mostrarMensaje(texto, esError = true) {

    mensajeFormulario.style.color =
        esError ? "#c0392b" : "#25834f";

    mensajeFormulario.textContent = texto;
}

function clasePrioridad(prioridad) {

    return {
        alta: "prioridad-alta",
        media: "prioridad-media",
        baja: "prioridad-baja"
    }[normalizarTexto(prioridad)] || "prioridad-media";
}

function claseEstado(estado) {

    switch (normalizarTexto(estado)) {
        case "resuelta":
            return "estado-disponible";
        case "en proceso":
            return "estado-entregada";
        case "cancelada":
            return "estado-cancelada";
        default:
            return "estado-proceso";
    }
}

// ============================================
// CARGAR CATÁLOGOS DESDE SQL SERVER
// ============================================

function llenarSelector(selector, elementos, obtenerId, obtenerTexto, textoInicial) {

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

function obtenerDepartamentoSeleccionado() {

    const id = Number(selectDepartamento.value);

    return catalogos.departamentos.find(
        d => d.idDepartamento === id
    ) || null;
}

// Solo se ofrecen ubicaciones del departamento elegido (o sin departamento),
// la misma regla que aplica el servidor al guardar.
function renderizarUbicaciones(idSeleccionado = selectUbicacion.value) {

    const departamento = obtenerDepartamentoSeleccionado();

    const disponibles = departamento
        ? catalogos.ubicaciones.filter(u =>
            !u.departamento ||
            mismoTexto(u.departamento, departamento.nombre))
        : [];

    let textoInicial = "Selecciona primero un departamento";

    if (departamento) {
        textoInicial = disponibles.length
            ? "Sin ubicación específica"
            : "Sin ubicaciones registradas en este departamento";
    }

    llenarSelector(
        selectUbicacion,
        disponibles,
        u => u.idUbicacion,
        u => u.nombre,
        textoInicial
    );

    selectUbicacion.disabled = disponibles.length === 0;

    const valor = String(idSeleccionado ?? "");

    if (valor && disponibles.some(u => String(u.idUbicacion) === valor)) {
        selectUbicacion.value = valor;
    }
}

function renderizarCatalogos() {

    llenarSelector(
        selectUsuario,
        catalogos.usuarios,
        u => u.idUsuario,
        u => `${u.nombreCompleto} (${u.correo})`,
        "Selecciona un usuario"
    );

    llenarSelector(
        selectCategoria,
        catalogos.categorias,
        c => c.idCategoria,
        c => c.nombre,
        "Selecciona una categoría"
    );

    llenarSelector(
        selectDepartamento,
        catalogos.departamentos,
        d => d.idDepartamento,
        d => d.nombre,
        "Selecciona un departamento"
    );

    renderizarUbicaciones("");
}

async function cargarCatalogos() {

    const datos = await solicitarAPI(`${API}/catalogos`);

    catalogos = {
        usuarios: Array.isArray(datos?.usuarios) ? datos.usuarios : [],
        categorias: Array.isArray(datos?.categorias) ? datos.categorias : [],
        departamentos: Array.isArray(datos?.departamentos) ? datos.departamentos : [],
        ubicaciones: Array.isArray(datos?.ubicaciones) ? datos.ubicaciones : []
    };

    renderizarCatalogos();
}

// ============================================
// CONSULTAR SOLICITUDES
// ============================================

async function cargarSolicitudes() {

    const datos = await solicitarAPI(API);

    solicitudes = Array.isArray(datos) ? datos : [];

    renderizarSolicitudes();
}

// ============================================
// ESTADÍSTICAS
// ============================================

function actualizarResumen() {

    document.getElementById("totalSolicitudes").textContent =
        solicitudes.length;

    document.getElementById("totalPendientes").textContent =
        solicitudes.filter(s => mismoTexto(s.estado, "Pendiente")).length;

    document.getElementById("totalAtendidas").textContent =
        solicitudes.filter(s => mismoTexto(s.estado, "Resuelta")).length;
}

// ============================================
// RENDERIZAR TABLA
// ============================================

function renderizarSolicitudes() {

    const termino = normalizarTexto(buscar.value);

    const resultados = solicitudes.filter(s => {

        const coincideTexto = !termino || [
            s.titulo,
            s.solicitante,
            s.categoria,
            s.departamento,
            s.ubicacion,
            s.idSolicitud
        ].some(valor =>
            normalizarTexto(valor).includes(termino)
        );

        const coincideEstado =
            !filtroEstado.value ||
            mismoTexto(s.estado, filtroEstado.value);

        const coincidePrioridad =
            !filtroPrioridad.value ||
            mismoTexto(s.prioridad, filtroPrioridad.value);

        return coincideTexto &&
            coincideEstado &&
            coincidePrioridad;
    });

    if (resultados.length === 0) {

        tabla.innerHTML = `
            <tr>
                <td colspan="7" class="sin-resultados">
                    ${solicitudes.length === 0
                        ? "Todavía no hay solicitudes registradas."
                        : "No se encontraron solicitudes con los filtros aplicados."}
                </td>
            </tr>
        `;

    } else {

        tabla.innerHTML = resultados.map(s => {

            const totalAyudas = Number(s.totalAyudas) || 0;

            const motivoBloqueo = totalAyudas > 0
                ? `No se puede eliminar: tiene ${totalAyudas} ayuda(s) registrada(s). Puedes marcarla como Cancelada.`
                : "";

            return `

            <tr>
                <td>
                    <div class="nombre-registro">

                        <div class="registro-icono">▤</div>

                        <div>
                            <strong>${escapar(s.titulo)}</strong>
                            <small>ID: ${escapar(s.idSolicitud)}${totalAyudas > 0 ? ` · ${totalAyudas} ayuda(s)` : ""}</small>
                        </div>

                    </div>
                </td>

                <td>${escapar(s.solicitante)}</td>

                <td>
                    ${escapar(s.categoria)}
                    <small class="dato-secundario">${escapar(s.departamento || "Sin departamento")}</small>
                </td>

                <td>
                    <span class="prioridad ${clasePrioridad(s.prioridad)}">
                        ${escapar(s.prioridad)}
                    </span>
                </td>

                <td>${formatoFecha(s.fechaPublicacion)}</td>

                <td>
                    <span class="estado ${claseEstado(s.estado)}">
                        ${escapar(s.estado)}
                    </span>
                </td>

                <td>
                    <div class="acciones">

                        <button
                            type="button"
                            class="btn-accion"
                            data-accion="ver"
                            data-id="${escapar(s.idSolicitud)}"
                            title="Ver detalles"
                            aria-label="Ver detalles">
                            ◉
                        </button>

                        <button
                            type="button"
                            class="btn-accion"
                            data-accion="editar"
                            data-id="${escapar(s.idSolicitud)}"
                            title="Editar"
                            aria-label="Editar">
                            ✎
                        </button>

                        <button
                            type="button"
                            class="btn-accion eliminar"
                            data-accion="eliminar"
                            data-id="${escapar(s.idSolicitud)}"
                            title="${escapar(motivoBloqueo || "Eliminar")}"
                            aria-label="${escapar(motivoBloqueo || "Eliminar")}"
                            ${motivoBloqueo ? "disabled" : ""}>
                            ×
                        </button>

                    </div>
                </td>
            </tr>

        `;
        }).join("");
    }

    document.getElementById("textoResultados").textContent =
        `Mostrando ${resultados.length} de ${solicitudes.length} registros`;

    actualizarResumen();
}

// ============================================
// ESTADO SEGÚN LAS AYUDAS VINCULADAS
// ============================================

function configurarEstado(solicitud = null) {

    let permitidos = ESTADOS_SIN_AYUDA;
    let seleccionado = "Pendiente";
    let texto = "El estado En proceso se asigna al vincular la solicitud con una oferta.";

    if (!solicitud) {

        permitidos = ESTADOS_NUEVA;
        texto = "Una solicitud nueva se registra como Pendiente o Activa. En proceso, Resuelta y Cancelada se gestionan después.";

    } else if (solicitud.tieneAyudaActiva) {

        permitidos = ["En proceso"];
        seleccionado = "En proceso";
        texto = "Tiene una ayuda en proceso. Finaliza o cancela esa ayuda desde Ofrecer ayuda para cambiar el estado.";

    } else if (solicitud.tieneAyudaFinalizada) {

        permitidos = ["Resuelta"];
        seleccionado = "Resuelta";
        texto = "Fue atendida mediante una ayuda finalizada, por eso permanece como Resuelta.";

    } else {

        const actual = ESTADOS_SIN_AYUDA.find(e => mismoTexto(e, solicitud.estado));

        seleccionado = actual || "Activa";

        if (!actual) {
            texto = `Figuraba como ${solicitud.estado || "sin estado"} sin una ayuda en proceso. Al guardar quedará como ${seleccionado}, salvo que elijas otro estado.`;
        }
    }

    Array.from(selectEstado.options).forEach(opcion => {
        opcion.disabled = !permitidos.includes(opcion.value);
    });

    selectEstado.value = seleccionado;
    selectEstado.disabled = permitidos.length === 1;

    ayudaEstado.textContent = texto;
}

// ============================================
// FORMULARIO: NUEVA SOLICITUD
// ============================================

function limpiarFormulario() {

    formulario.reset();

    // Quita la categoría inactiva añadida al editar un registro antiguo.
    selectCategoria
        .querySelectorAll("option[data-temporal]")
        .forEach(opcion => opcion.remove());

    document.getElementById("solicitudId").value = "";

    document.getElementById("tituloModal").textContent =
        "Nueva solicitud";

    campoFecha.max = obtenerFechaLocal();
    campoFecha.value = obtenerFechaLocal();

    renderizarUbicaciones("");

    configurarEstado(null);

    mostrarMensaje("", false);
}

// ============================================
// FORMULARIO: EDITAR SOLICITUD
// ============================================

function idDepartamentoDeSolicitud(solicitud) {

    if (solicitud.idDepartamento) {
        return String(solicitud.idDepartamento);
    }

    // Registros antiguos sin id_departamento: se intenta por el nombre mostrado.
    const porNombre = catalogos.departamentos.find(
        d => mismoTexto(d.nombre, solicitud.departamento)
    );

    return porNombre ? String(porNombre.idDepartamento) : "";
}

function editarSolicitud(id) {

    const solicitud = solicitudes.find(
        s => s.idSolicitud === id
    );

    if (!solicitud) return;

    limpiarFormulario();

    document.getElementById("tituloModal").textContent =
        "Editar solicitud";

    document.getElementById("solicitudId").value =
        solicitud.idSolicitud;

    document.getElementById("tituloSolicitud").value =
        solicitud.titulo ?? "";

    selectUsuario.value =
        solicitud.idUsuario ?? "";

    selectCategoria.value =
        solicitud.idCategoria ?? "";

    const avisos = [];

    if (solicitud.idCategoria && selectCategoria.value !== String(solicitud.idCategoria)) {

        const opcion = new Option(
            `${solicitud.categoria || "Categoría"} (inactiva)`,
            solicitud.idCategoria
        );

        opcion.dataset.temporal = "true";
        opcion.disabled = true;

        selectCategoria.appendChild(opcion);
        selectCategoria.value = "";

        avisos.push(`La categoría registrada (${solicitud.categoria}) está inactiva; selecciona una categoría activa.`);
    }

    selectDepartamento.value =
        idDepartamentoDeSolicitud(solicitud);

    renderizarUbicaciones(solicitud.idUbicacion ?? "");

    if (solicitud.idUbicacion &&
        selectUbicacion.value !== String(solicitud.idUbicacion)) {

        avisos.push(`La ubicación registrada (${solicitud.direccion || solicitud.ubicacion}) no pertenece al departamento seleccionado; elige otra o déjala vacía.`);
    }

    selectPrioridad.value =
        PRIORIDADES.find(p => mismoTexto(p, solicitud.prioridad)) || "Media";

    configurarEstado(solicitud);

    campoFecha.value =
        fechaParaInput(solicitud.fechaPublicacion);

    document.getElementById("descripcionSolicitud").value =
        solicitud.descripcion ?? "";

    if (avisos.length) {
        mostrarMensaje(avisos.join(" "));
    }

    modal.showModal();
}

// ============================================
// CONSULTAR DETALLES
// ============================================

function verDetalles(id) {

    const solicitud = solicitudes.find(
        s => s.idSolicitud === id
    );

    if (!solicitud) return;

    document.getElementById("detalleTitulo").textContent =
        solicitud.titulo;

    const totalAyudas = Number(solicitud.totalAyudas) || 0;

    let situacionAyudas = "Sin ayudas vinculadas";

    if (solicitud.tieneAyudaActiva) {
        situacionAyudas = `${totalAyudas} ayuda(s) registrada(s); una está en proceso`;
    } else if (solicitud.tieneAyudaFinalizada) {
        situacionAyudas = `${totalAyudas} ayuda(s) registrada(s); atendida con una ayuda finalizada`;
    } else if (totalAyudas > 0) {
        situacionAyudas = `${totalAyudas} ayuda(s) cancelada(s)`;
    }

    const campos = [
        ["Identificador", solicitud.idSolicitud],
        ["Solicitante", solicitud.solicitante],
        ["Categoría", solicitud.categoria],
        ["Departamento", solicitud.departamento || "Sin departamento"],
        ["Ubicación específica", solicitud.direccion || "Sin ubicación específica"],
        ["Prioridad", solicitud.prioridad],
        ["Fecha de publicación", formatoFecha(solicitud.fechaPublicacion)],
        ["Estado", solicitud.estado],
        ["Ayudas", situacionAyudas],
        ["Descripción", solicitud.descripcion]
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
// ELIMINAR SOLICITUD
// ============================================

async function eliminarSolicitud(id) {

    const solicitud = solicitudes.find(
        s => s.idSolicitud === id
    );

    if (!solicitud) return;

    const confirmar = await Modales.confirmar({
        titulo: "¿Eliminar la solicitud?",
        mensaje: `Se eliminará la solicitud «${solicitud.titulo}».`,
        textoConfirmar: "Eliminar solicitud"
    });

    if (!confirmar) return;

    try {

        const respuesta = await solicitarAPI(`${API}/${id}`, {
            method: "DELETE"
        });

        await cargarSolicitudes();

        alert(respuesta?.mensaje || "Solicitud eliminada correctamente.");

    } catch (error) {

        alert(error.message);
    }
}

// ============================================
// GUARDAR: CREAR O ACTUALIZAR
// ============================================

formulario.addEventListener("submit", async evento => {

    evento.preventDefault();

    if (!formulario.reportValidity()) return;

    const id = document.getElementById("solicitudId").value;

    const registro = {

        idUsuario: Number(selectUsuario.value),

        idCategoria: Number(selectCategoria.value),

        idDepartamento: Number(selectDepartamento.value),

        idUbicacion: selectUbicacion.value
            ? Number(selectUbicacion.value)
            : null,

        titulo: document.getElementById("tituloSolicitud")
            .value.trim(),

        descripcion: document.getElementById("descripcionSolicitud")
            .value.trim(),

        fechaPublicacion: campoFecha.value
            ? `${campoFecha.value}T00:00:00`
            : null,

        prioridad: selectPrioridad.value,

        estado: selectEstado.value
    };

    if (
        !registro.idUsuario ||
        !registro.idCategoria ||
        !registro.idDepartamento
    ) {

        mostrarMensaje(
            "Selecciona un usuario, una categoría y un departamento válidos."
        );

        return;
    }

    if (!registro.titulo || !registro.descripcion) {

        mostrarMensaje(
            "Completa todos los campos obligatorios."
        );

        return;
    }

    if (campoFecha.value && campoFecha.value > obtenerFechaLocal()) {

        mostrarMensaje(
            "La fecha de publicación no puede ser posterior a hoy."
        );

        return;
    }

    const botonGuardar =
        formulario.querySelector('button[type="submit"]');

    botonGuardar.disabled = true;

    botonGuardar.textContent = "Guardando...";

    try {

        const url = id
            ? `${API}/${id}`
            : API;

        const metodo = id
            ? "PUT"
            : "POST";

        const respuesta = await solicitarAPI(url, {
            method: metodo,
            body: JSON.stringify(registro)
        });

        await cargarSolicitudes();

        modal.close();

        alert(
            respuesta?.mensaje ||
            (id
                ? "Solicitud actualizada correctamente."
                : "Solicitud creada correctamente.")
        );

    } catch (error) {

        mostrarMensaje(error.message);

    } finally {

        botonGuardar.disabled = false;

        botonGuardar.textContent = "Guardar solicitud";
    }
});

// ============================================
// EVENTOS DE LOS BOTONES
// ============================================

document.getElementById("btnNuevaSolicitud")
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

selectDepartamento.addEventListener("change", () => {

    renderizarUbicaciones();
});

// ============================================
// BÚSQUEDA Y FILTROS
// ============================================

buscar.addEventListener("input", renderizarSolicitudes);

filtroEstado.addEventListener(
    "change",
    renderizarSolicitudes
);

filtroPrioridad.addEventListener(
    "change",
    renderizarSolicitudes
);

document.getElementById("btnLimpiarFiltros")
    .addEventListener("click", () => {

        buscar.value = "";
        filtroEstado.value = "";
        filtroPrioridad.value = "";

        renderizarSolicitudes();
    });

// ============================================
// ACCIONES DE LA TABLA
// ============================================

tabla.addEventListener("click", evento => {

    const boton = evento.target.closest(
        "button[data-accion]"
    );

    if (!boton || boton.disabled) return;

    const id = Number(boton.dataset.id);

    if (boton.dataset.accion === "ver") {
        verDetalles(id);
    }

    if (boton.dataset.accion === "editar") {
        editarSolicitud(id);
    }

    if (boton.dataset.accion === "eliminar") {
        eliminarSolicitud(id);
    }
});

// ============================================
// INICIALIZACIÓN
// ============================================

async function inicializar() {

    try {

        await Promise.all([
            cargarCatalogos(),
            cargarSolicitudes()
        ]);

    } catch (error) {

        console.error("Error al inicializar solicitudes:", error);

        tabla.innerHTML = `
            <tr>
                <td colspan="7" class="sin-resultados">
                    No fue posible cargar las solicitudes.
                    Verifica tu sesión y la conexión con el servidor.
                </td>
            </tr>
        `;

        document.getElementById("textoResultados").textContent =
            error.message;
    }
}

inicializar();

"use strict";

// ============================================
// ELEMENTOS DEL DOCUMENTO
// ============================================

const tabla = document.getElementById("tablaOfertas");
const tablaAyudas = document.getElementById("tablaAyudas");

const buscar = document.getElementById("buscarOferta");
const filtroCategoria = document.getElementById("filtroCategoria");
const filtroEstado = document.getElementById("filtroEstado");

const modal = document.getElementById("modalOferta");
const modalDetalles = document.getElementById("modalDetalles");
const modalAyuda = document.getElementById("modalAyuda");

const formulario = document.getElementById("formOferta");
const formularioAyuda = document.getElementById("formularioAyuda");

const selectUsuario = document.getElementById("usuarioOferta");
const selectCategoria = document.getElementById("categoriaOferta");
const selectUbicacion = document.getElementById("ubicacionOferta");

const selectSolicitudAyuda = document.getElementById("solicitudAyuda");
const selectOfertaAyuda = document.getElementById("ofertaAyuda");

const mensajeFormulario = document.getElementById("mensajeOferta");
const mensajeAyuda = document.getElementById("mensajeAyuda");

const API = "/api/ofertas-ayuda";
const API_AYUDAS = "/api/ayudas";

let ofertas = [];
let ayudas = [];

let catalogos = {
    usuarios: [],
    categorias: [],
    ubicaciones: []
};

let catalogosAyudas = {
    solicitudes: [],
    ofertas: []
};

// ============================================
// COMUNICACIÓN CON LA API
// ============================================

async function solicitarAPI(url, opciones = {}) {

    const configuracion = {
        ...opciones,
        credentials: "same-origin",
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

function normalizarEstado(estado) {

    return String(estado ?? "")
        .trim()
        .toLocaleLowerCase("es");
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

    if (!mensajeFormulario) return;

    mensajeFormulario.style.color =
        esError ? "#c0392b" : "#25834f";

    mensajeFormulario.textContent = texto;
}

function mostrarMensajeAyuda(texto, esError = true) {

    if (!mensajeAyuda) return;

    mensajeAyuda.style.color =
        esError ? "#c0392b" : "#25834f";

    mensajeAyuda.textContent = texto;
}

function claseEstado(estado) {

    const valor = normalizarEstado(estado);

    const clases = {
        "disponible": "estado-disponible",
        "en proceso": "estado-proceso",
        "en proceso ": "estado-proceso",
        "finalizada": "estado-entregada",
        "finalizado": "estado-entregada",
        "activa": "estado-disponible",
        "pendiente": "estado-proceso",
        "resuelta": "estado-entregada",
        "cancelada": "estado-cancelada"
    };

    return clases[valor] || "estado-proceso";
}

// ============================================
// LLENAR SELECTORES
// ============================================

function llenarSelector(
    selector,
    elementos,
    obtenerId,
    obtenerTexto,
    textoInicial
) {

    if (!selector) return;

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

// ============================================
// CARGAR CATÁLOGOS DE OFERTAS
// ============================================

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
        selectUbicacion,
        catalogos.ubicaciones,
        u => u.idUbicacion,
        u => u.nombre,
        "Sin ubicación específica"
    );

    llenarSelector(
        filtroCategoria,
        catalogos.categorias,
        c => c.idCategoria,
        c => c.nombre,
        "Todas las categorías"
    );

    llenarSelector(
        filtroEstado,
        [
            { estado: "Disponible" },
            { estado: "En proceso" },
            { estado: "Finalizada" }
        ],
        e => e.estado,
        e => e.estado,
        "Todos los estados"
    );
}

async function cargarCatalogos() {

    catalogos = await solicitarAPI(`${API}/catalogos`);

    renderizarCatalogos();
}

// ============================================
// CARGAR CATÁLOGOS DE AYUDAS
// ============================================

async function cargarCatalogosAyudas() {

    const datos = await solicitarAPI(
        `${API_AYUDAS}/catalogos`
    );

    catalogosAyudas = {
        solicitudes: Array.isArray(datos?.solicitudes) ? datos.solicitudes : [],
        ofertas: Array.isArray(datos?.ofertas) ? datos.ofertas : []
    };

    llenarSelector(
        selectSolicitudAyuda,
        catalogosAyudas.solicitudes,
        s => s.idSolicitud,
        s => `${s.titulo} · ${s.solicitante} · ${s.categoria} · ${s.departamento} (${s.estado}, prioridad ${s.prioridad})`,
        "Selecciona una solicitud"
    );

    renderizarOfertasParaAyuda();
}

// Ofertas compatibles con la solicitud elegida: se excluyen las de la misma
// persona (el servidor también lo impide) y se agrupan por categoría.
function renderizarOfertasParaAyuda() {

    if (!selectOfertaAyuda) return;

    const idSolicitud = Number(selectSolicitudAyuda?.value);

    const solicitud = catalogosAyudas.solicitudes.find(
        s => s.idSolicitud === idSolicitud
    );

    const valorPrevio = selectOfertaAyuda.value;

    selectOfertaAyuda.replaceChildren();

    const opcionInicial = document.createElement("option");

    opcionInicial.value = "";

    selectOfertaAyuda.appendChild(opcionInicial);

    if (!solicitud) {

        opcionInicial.textContent = "Selecciona primero una solicitud";
        selectOfertaAyuda.disabled = true;

        return;
    }

    const compatibles = catalogosAyudas.ofertas.filter(
        o => o.idUsuario !== solicitud.idUsuario
    );

    const mismaCategoria = compatibles.filter(
        o => o.idCategoria === solicitud.idCategoria
    );

    const otrasCategorias = compatibles.filter(
        o => o.idCategoria !== solicitud.idCategoria
    );

    opcionInicial.textContent = compatibles.length
        ? "Selecciona una oferta"
        : "No hay ofertas disponibles de otras personas";

    const agregarGrupo = (etiqueta, elementos) => {

        if (elementos.length === 0) return;

        const grupo = document.createElement("optgroup");

        grupo.label = etiqueta;

        elementos.forEach(o => {

            const opcion = document.createElement("option");

            opcion.value = o.idOferta;
            opcion.textContent = `${o.titulo} · ${o.oferente} · ${o.categoria}`;

            grupo.appendChild(opcion);
        });

        selectOfertaAyuda.appendChild(grupo);
    };

    agregarGrupo(`Misma categoría (${solicitud.categoria})`, mismaCategoria);
    agregarGrupo("Otras categorías", otrasCategorias);

    selectOfertaAyuda.disabled = compatibles.length === 0;

    if (valorPrevio && compatibles.some(o => String(o.idOferta) === valorPrevio)) {
        selectOfertaAyuda.value = valorPrevio;
    }
}

// ============================================
// CONSULTAR OFERTAS
// ============================================

async function cargarOfertas() {

    ofertas = await solicitarAPI(API);

    renderizarOfertas();
}

// ============================================
// CONSULTAR AYUDAS
// ============================================

async function cargarAyudas() {

    ayudas = await solicitarAPI(API_AYUDAS);

    renderizarAyudas();
}

// ============================================
// ACTUALIZAR RESUMEN
// ============================================

function actualizarResumen() {

    document.getElementById("totalOfertas").textContent =
        ofertas.length;

    document.getElementById("ofertasDisponibles").textContent =
        ofertas.filter(
            o => normalizarEstado(o.estado) === "disponible"
        ).length;

    document.getElementById("ofertasFinalizadas").textContent =
        ofertas.filter(
            o => normalizarEstado(o.estado) === "finalizada"
        ).length;
}

// ============================================
// RENDERIZAR TABLA DE OFERTAS
// ============================================

function renderizarOfertas() {

    const termino = buscar.value
        .trim()
        .toLocaleLowerCase("es");

    const resultados = ofertas.filter(o => {

        const coincideTexto = [
            o.titulo,
            o.usuario,
            o.categoria,
            o.ubicacion,
            o.idOferta
        ].some(valor =>
            String(valor ?? "")
                .toLocaleLowerCase("es")
                .includes(termino)
        );

        const coincideCategoria =
            !filtroCategoria.value ||
            String(o.idCategoria) === filtroCategoria.value;

        const coincideEstado =
            !filtroEstado.value ||
            normalizarEstado(o.estado) ===
            normalizarEstado(filtroEstado.value);

        return coincideTexto &&
            coincideCategoria &&
            coincideEstado;
    });

    if (resultados.length === 0) {

        tabla.innerHTML = `
            <tr>
                <td colspan="7" class="sin-resultados">
                    No se encontraron ofertas.
                </td>
            </tr>
        `;

    } else {

        tabla.innerHTML = resultados.map(o => {

            const finalizada =
                normalizarEstado(o.estado) === "finalizada";

            const tieneHistorial =
                Boolean(o.tieneAyudaRelacionada);

            const tieneAyudaActiva =
                Boolean(o.tieneAyudaActiva);

            const bloqueada =
                tieneHistorial || finalizada;

            let mensajeVinculacion = "";

            if (tieneAyudaActiva) {

                mensajeVinculacion = `
                    <small class="oferta-vinculada">
                        Ayuda en proceso
                    </small>
                `;

            } else if (finalizada) {

                mensajeVinculacion = `
                    <small class="oferta-vinculada">
                        Oferta cerrada
                    </small>
                `;

            } else if (tieneHistorial) {

                mensajeVinculacion = `
                    <small class="oferta-vinculada">
                        Historial de ayudas
                    </small>
                `;
            }

            const botonFinalizar =
                !finalizada && !tieneAyudaActiva
                    ? `
                        <button
                            type="button"
                            class="btn-accion"
                            data-accion="finalizar-oferta"
                            data-id="${o.idOferta}"
                            title="Finalizar oferta"
                            aria-label="Finalizar oferta">
                            ✓
                        </button>
                    `
                    : "";

            return `
                <tr>

                    <td>
                        <div class="nombre-registro">

                            <div class="registro-icono">✚</div>

                            <div>
                                <strong>${escapar(o.titulo)}</strong>
                                <small>ID: ${o.idOferta}</small>
                            </div>

                        </div>
                    </td>

                    <td>${escapar(o.usuario)}</td>

                    <td>${escapar(o.categoria)}</td>

                    <td>${escapar(o.ubicacion)}</td>

                    <td>${formatoFecha(o.fechaPublicacion)}</td>

                    <td>

                        <span class="estado ${claseEstado(o.estado)}">
                            ${escapar(o.estado)}
                        </span>

                        ${mensajeVinculacion}

                    </td>

                    <td>

                        <div class="acciones">

                            <button
                                type="button"
                                class="btn-accion"
                                data-accion="ver"
                                data-id="${o.idOferta}"
                                title="Ver detalles"
                                aria-label="Ver detalles">
                                ◉
                            </button>

                            <button
                                type="button"
                                class="btn-accion"
                                data-accion="editar"
                                data-id="${o.idOferta}"
                                title="${bloqueada
                    ? "No se puede editar: tiene historial de ayudas o está finalizada"
                    : "Editar"}"
                                aria-label="Editar"
                                ${bloqueada ? "disabled" : ""}>
                                ✎
                            </button>

                            <button
                                type="button"
                                class="btn-accion eliminar"
                                data-accion="eliminar"
                                data-id="${o.idOferta}"
                                title="${bloqueada
                    ? "No se puede eliminar: tiene historial de ayudas o está finalizada"
                    : "Eliminar"}"
                                aria-label="Eliminar"
                                ${bloqueada ? "disabled" : ""}>
                                ×
                            </button>

                            ${botonFinalizar}

                        </div>

                    </td>

                </tr>
            `;

        }).join("");
    }

    const contadorOfertas = document.getElementById(
        "textoResultados"
    );

    if (contadorOfertas) {

        contadorOfertas.textContent =
            `Mostrando ${resultados.length} de ${ofertas.length} registros`;

    }

    actualizarResumen();
}

// ============================================
// RENDERIZAR TABLA DE AYUDAS
// ============================================


function renderizarAyudas() {

    if (!tablaAyudas) return;

    const contador = document.getElementById(
        "textoResultadosAyudas"
    );

    if (ayudas.length === 0) {

        tablaAyudas.innerHTML = `
            <tr>
                <td colspan="6" class="sin-resultados">
                    No hay ayudas relacionadas registradas.
                </td>
            </tr>
        `;

        if (contador) {
            contador.textContent = "Mostrando 0 de 0 registros";
        }

        return;
    }

    tablaAyudas.innerHTML = ayudas.map(a => {

        const estadoActivo =
            normalizarEstado(a.estado) === "en proceso";

        let acciones = `
            <span class="ayuda-historial">
                Registro histórico
            </span>
        `;

        if (estadoActivo) {

            acciones = `
                <div class="acciones">

                    <button
                        type="button"
                        class="btn-accion"
                        data-accion-ayuda="finalizar"
                        data-id="${escapar(a.idAyuda)}"
                        title="Marcar como finalizada"
                        aria-label="Finalizar ayuda">
                        ✓
                    </button>

                    <button
                        type="button"
                        class="btn-accion eliminar"
                        data-accion-ayuda="cancelar"
                        data-id="${escapar(a.idAyuda)}"
                        title="Cancelar ayuda"
                        aria-label="Cancelar ayuda">
                        ×
                    </button>

                </div>
            `;
        }

        return `
            <tr>

                <td>${escapar(a.idAyuda)}</td>

                <td>
                    <strong>${escapar(a.solicitud)}</strong>
                    <small class="dato-secundario">
                        ${escapar(a.solicitante)} · ${escapar(a.categoria)} · ${escapar(a.departamento)} · Prioridad ${escapar(a.prioridad)}
                    </small>
                </td>

                <td>
                    <strong>${escapar(a.oferta)}</strong>
                    <small class="dato-secundario">${escapar(a.oferente)}</small>
                </td>

                <td>${formatoFecha(a.fecha)}</td>

                <td>
                    <span class="estado ${claseEstado(a.estado)}">
                        ${escapar(a.estado)}
                    </span>
                </td>

                <td>${acciones}</td>

            </tr>
        `;

    }).join("");

    if (contador) {
        contador.textContent =
            `Mostrando ${ayudas.length} de ${ayudas.length} registros`;
    }
}


// ============================================
// ACTUALIZAR TODOS LOS REGISTROS RELACIONADOS
// ============================================

async function actualizarSeguimiento() {

    await Promise.all([
        cargarOfertas(),
        cargarAyudas(),
        cargarCatalogosAyudas()
    ]);
}

// ============================================
// LIMPIAR FORMULARIO DE OFERTA
// ============================================

function limpiarFormulario() {

    formulario.reset();

    document.getElementById("ofertaId").value = "";

    document.getElementById("tituloModal").textContent =
        "Nueva oferta";

    document.getElementById("fechaOferta").value =
        obtenerFechaLocal();

    mostrarMensaje("", false);
}

// ============================================
// EDITAR OFERTA
// ============================================

function editarOferta(id) {

    const oferta = ofertas.find(
        o => o.idOferta === id
    );

    if (!oferta) return;

    if (
        oferta.tieneAyudaRelacionada ||
        normalizarEstado(oferta.estado) === "finalizada"
    ) {

        alert(
            "Esta oferta tiene historial de ayudas o ya fue finalizada. No puede editarse."
        );

        return;
    }

    limpiarFormulario();

    document.getElementById("tituloModal").textContent =
        "Editar oferta";

    document.getElementById("ofertaId").value =
        oferta.idOferta;

    document.getElementById("tituloOferta").value =
        oferta.titulo;

    selectUsuario.value =
        oferta.idUsuario ?? "";

    selectCategoria.value =
        oferta.idCategoria ?? "";

    selectUbicacion.value =
        oferta.idUbicacion ?? "";

    document.getElementById("descripcionOferta").value =
        oferta.descripcion;

    document.getElementById("fechaOferta").value =
        fechaParaInput(oferta.fechaPublicacion);

    modal.showModal();
}

// ============================================
// VER DETALLES DE OFERTA
// ============================================

function verDetalles(id) {

    const oferta = ofertas.find(
        o => o.idOferta === id
    );

    if (!oferta) return;

    document.getElementById("detalleTitulo").textContent =
        oferta.titulo;

    const campos = [
        ["Identificador", oferta.idOferta],
        ["Usuario oferente", oferta.usuario],
        ["Categoría", oferta.categoria],
        ["Ubicación", oferta.ubicacion],
        ["Fecha de publicación", formatoFecha(oferta.fechaPublicacion)],
        ["Estado", oferta.estado],
        ["Descripción", oferta.descripcion],
        [
            "Ayuda relacionada",
            oferta.tieneAyudaRelacionada ? "Sí" : "No"
        ],
        [
            "Ayuda activa",
            oferta.tieneAyudaActiva ? "Sí" : "No"
        ]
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
// ELIMINAR OFERTA
// ============================================

async function eliminarOferta(id) {

    const oferta = ofertas.find(
        o => o.idOferta === id
    );

    if (!oferta) return;

    if (
        oferta.tieneAyudaRelacionada ||
        normalizarEstado(oferta.estado) === "finalizada"
    ) {

        alert(
            "No se puede eliminar una oferta que tiene historial de ayudas o está finalizada."
        );

        return;
    }

    const confirmar = await Modales.confirmar({
        titulo: "¿Eliminar la oferta?",
        mensaje: `Se eliminará la oferta «${oferta.titulo}».`,
        textoConfirmar: "Eliminar oferta"
    });

    if (!confirmar) return;

    try {

        const respuesta = await solicitarAPI(`${API}/${id}`, {
            method: "DELETE"
        });

        await cargarOfertas();
        await cargarCatalogosAyudas();

        alert(
            respuesta?.mensaje ||
            "Oferta eliminada correctamente."
        );

    } catch (error) {

        alert(error.message);
    }
}

// ============================================
// CREAR O ACTUALIZAR OFERTA
// ============================================

formulario.addEventListener("submit", async evento => {

    evento.preventDefault();

    if (!formulario.reportValidity()) return;

    const id = document.getElementById("ofertaId").value;

    const fecha = document.getElementById("fechaOferta").value;

    const registro = {

        idUsuario: Number(selectUsuario.value),

        idCategoria: Number(selectCategoria.value),

        idUbicacion: selectUbicacion.value
            ? Number(selectUbicacion.value)
            : null,

        titulo: document.getElementById("tituloOferta")
            .value.trim(),

        descripcion: document.getElementById("descripcionOferta")
            .value.trim(),

        fechaPublicacion: fecha
            ? `${fecha}T00:00:00`
            : null
    };

    if (
        !registro.idUsuario ||
        !registro.idCategoria
    ) {

        mostrarMensaje(
            "Selecciona un usuario y una categoría válidos."
        );

        return;
    }

    if (!registro.titulo || !registro.descripcion) {

        mostrarMensaje(
            "Completa todos los campos obligatorios."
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

        await cargarOfertas();
        await cargarCatalogosAyudas();

        modal.close();

        alert(
            respuesta?.mensaje ||
            (id
                ? "Oferta actualizada correctamente."
                : "Oferta creada correctamente.")
        );

    } catch (error) {

        mostrarMensaje(error.message);

    } finally {

        botonGuardar.disabled = false;
        botonGuardar.textContent = "Guardar oferta";
    }
});

// ============================================
// ABRIR MODAL PARA REGISTRAR AYUDA
// ============================================

async function abrirModalAyuda() {

    if (!modalAyuda || !formularioAyuda) return;

    try {

        formularioAyuda.reset();

        mostrarMensajeAyuda("", false);

        await cargarCatalogosAyudas();

        if (catalogosAyudas.solicitudes.length === 0) {

            alert(
                "No hay solicitudes disponibles para relacionar."
            );

            return;
        }

        if (catalogosAyudas.ofertas.length === 0) {

            alert(
                "No hay ofertas disponibles para relacionar."
            );

            return;
        }

        modalAyuda.showModal();

    } catch (error) {

        alert(
            `No fue posible cargar los catálogos: ${error.message}`
        );
    }
}

// ============================================
// REGISTRAR AYUDA RELACIONADA
// ============================================

if (formularioAyuda) {

    formularioAyuda.addEventListener("submit", async evento => {

        evento.preventDefault();

        if (!formularioAyuda.reportValidity()) return;

        const idSolicitud = Number(
            selectSolicitudAyuda.value
        );

        const idOferta = Number(
            selectOfertaAyuda.value
        );

        if (!idSolicitud || !idOferta) {

            mostrarMensajeAyuda(
                "Selecciona una solicitud y una oferta válidas."
            );

            return;
        }

        const botonGuardar =
            formularioAyuda.querySelector('button[type="submit"]');

        botonGuardar.disabled = true;
        botonGuardar.textContent = "Vinculando...";

        try {

            const respuesta = await solicitarAPI(API_AYUDAS, {
                method: "POST",
                body: JSON.stringify({
                    idSolicitud,
                    idOferta
                })
            });

            await actualizarSeguimiento();

            formularioAyuda.reset();
            modalAyuda.close();

            alert(
                respuesta?.mensaje ||
                "La ayuda se relacionó correctamente."
            );

        } catch (error) {

            mostrarMensajeAyuda(error.message);

        } finally {

            botonGuardar.disabled = false;
            botonGuardar.textContent = "Vincular ayuda";
        }
    });
}

// ============================================
// FINALIZAR O CANCELAR AYUDA
// ============================================

async function cambiarEstadoAyuda(id, nuevoEstado) {

    const ayuda = ayudas.find(
        a => a.idAyuda === id
    );

    if (!ayuda) return;

    const accion = nuevoEstado === "Finalizada"
        ? "finalizar"
        : "cancelar";

    const confirmar = await Modales.confirmar({
        titulo: accion === "finalizar" ? "¿Finalizar esta ayuda?" : "¿Cancelar esta ayuda?",
        mensaje: `La ayuda está relacionada con «${ayuda.solicitud}».`,
        textoConfirmar: accion === "finalizar" ? "Finalizar ayuda" : "Cancelar ayuda",
        textoCancelar: "Volver",
        tipo: accion === "finalizar" ? "info" : "peligro"
    });

    if (!confirmar) return;

    try {

        const respuesta = await solicitarAPI(
            `${API_AYUDAS}/${id}/estado`,
            {
                method: "PUT",
                body: JSON.stringify({
                    estado: nuevoEstado
                })
            }
        );

        await actualizarSeguimiento();

        alert(
            respuesta?.mensaje ||
            `La ayuda fue marcada como ${nuevoEstado.toLowerCase()}.`
        );

    } catch (error) {

        alert(error.message);
    }
}

// ============================================
// FINALIZAR OFERTA
// ============================================

async function finalizarOferta(id) {

    const oferta = ofertas.find(
        o => o.idOferta === id
    );

    if (!oferta) return;

    if (normalizarEstado(oferta.estado) === "finalizada") {

        alert("Esta oferta ya está finalizada.");

        return;
    }

    if (oferta.tieneAyudaActiva) {

        alert(
            "No puedes finalizar esta oferta mientras tenga ayudas en proceso."
        );

        return;
    }

    const confirmar = await Modales.confirmar({
        titulo: "¿Finalizar la oferta?",
        mensaje: `Esta acción cerrará la oferta «${oferta.titulo}».`,
        textoConfirmar: "Finalizar oferta",
        textoCancelar: "Volver",
        tipo: "info"
    });

    if (!confirmar) return;

    try {

        const respuesta = await solicitarAPI(
            `${API_AYUDAS}/ofertas/${id}/finalizar`,
            {
                method: "PUT"
            }
        );

        await actualizarSeguimiento();

        alert(
            respuesta?.mensaje ||
            "La oferta fue finalizada correctamente."
        );

    } catch (error) {

        alert(error.message);
    }
}

// ============================================
// BOTONES DE LOS MODALES
// ============================================

document.getElementById("btnNuevaOferta")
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

document.getElementById("btnNuevaAyuda")
    ?.addEventListener("click", abrirModalAyuda);

selectSolicitudAyuda
    ?.addEventListener("change", renderizarOfertasParaAyuda);

document.getElementById("btnCerrarAyuda")
    ?.addEventListener("click", () => modalAyuda?.close());

document.getElementById("btnCancelarAyuda")
    ?.addEventListener("click", () => modalAyuda?.close());

// ============================================
// BÚSQUEDA Y FILTROS
// ============================================

buscar.addEventListener("input", renderizarOfertas);

filtroCategoria.addEventListener(
    "change",
    renderizarOfertas
);

filtroEstado.addEventListener(
    "change",
    renderizarOfertas
);

document.getElementById("btnLimpiarFiltros")
    .addEventListener("click", () => {

        buscar.value = "";
        filtroCategoria.value = "";
        filtroEstado.value = "";

        renderizarOfertas();
    });

// ============================================
// ACCIONES DE LA TABLA DE OFERTAS
// ============================================

tabla.addEventListener("click", evento => {

    const boton = evento.target.closest(
        "button[data-accion]"
    );

    if (!boton || boton.disabled) return;

    const id = Number(boton.dataset.id);

    switch (boton.dataset.accion) {

        case "ver":
            verDetalles(id);
            break;

        case "editar":
            editarOferta(id);
            break;

        case "eliminar":
            eliminarOferta(id);
            break;

        case "finalizar-oferta":
            finalizarOferta(id);
            break;
    }
});

// ============================================
// ACCIONES DE LA TABLA DE AYUDAS
// ============================================

if (tablaAyudas) {

    tablaAyudas.addEventListener("click", evento => {

        const boton = evento.target.closest(
            "button[data-accion-ayuda]"
        );

        if (!boton || boton.disabled) return;

        const id = Number(boton.dataset.id);

        switch (boton.dataset.accionAyuda) {

            case "finalizar":
                cambiarEstadoAyuda(id, "Finalizada");
                break;

            case "cancelar":
                cambiarEstadoAyuda(id, "Cancelada");
                break;
        }
    });
}

// ============================================
// INICIALIZACIÓN
// ============================================

async function inicializar() {

    try {

        await Promise.all([
            cargarCatalogos(),
            cargarOfertas(),
            cargarCatalogosAyudas(),
            cargarAyudas()
        ]);

    } catch (error) {

        console.error(
            "Error al inicializar Ofrecer ayuda:",
            error
        );

        tabla.innerHTML = `
            <tr>
                <td colspan="7" class="sin-resultados">
                    No fue posible cargar las ofertas.
                    Comprueba tu sesión y la conexión con el servidor.
                </td>
            </tr>
        `;

        const contadorOfertas = document.getElementById(
            "textoResultados"
        );

        if (contadorOfertas) {
            contadorOfertas.textContent = error.message;
        }
    }
}

inicializar();

"use strict";

document.addEventListener("DOMContentLoaded", () => {

    // =========================================
    // ESTADO DEL MÓDULO
    // =========================================

    let usuarios = [];
    let idUsuarioActual = null;

    // =========================================
    // ELEMENTOS HTML
    // =========================================

    const tablaUsuarios = document.getElementById("tablaUsuarios");

    const buscarUsuario = document.getElementById("buscarUsuario");
    const filtroRol = document.getElementById("filtroRol");

    const totalUsuarios = document.getElementById("totalUsuarios");
    const totalCiudadanos = document.getElementById("totalCiudadanos");
    const totalAdministradores = document.getElementById("totalAdministradores");

    const contadorUsuarios = document.getElementById("contadorUsuarios");
    const mensajeVacio = document.getElementById("mensajeVacio");

    const modalUsuario = document.getElementById("modalUsuario");
    const modalDetalleUsuario = document.getElementById("modalDetalleUsuario");

    const formularioUsuario = document.getElementById("formularioUsuario");

    const btnNuevoUsuario = document.getElementById("btnNuevoUsuario");
    const cerrarModalUsuario = document.getElementById("cerrarModalUsuario");
    const cancelarUsuario = document.getElementById("cancelarUsuario");
    const cerrarDetalleUsuario = document.getElementById("cerrarDetalleUsuario");
    const cerrarDetalleBoton = document.getElementById("cerrarDetalleBoton");

    const tituloModalUsuario = document.getElementById("tituloModalUsuario");
    const contenidoDetalleUsuario = document.getElementById("contenidoDetalleUsuario");

    const campoIdUsuario = document.getElementById("idUsuario");
    const nombreUsuario = document.getElementById("nombreUsuario");
    const apellidoUsuario = document.getElementById("apellidoUsuario");
    const correoUsuario = document.getElementById("correoUsuario");
    const telefonoUsuario = document.getElementById("telefonoUsuario");
    const departamentoUsuario = document.getElementById("departamentoUsuario");
    const direccionUsuario = document.getElementById("direccionUsuario");
    const biografiaUsuario = document.getElementById("biografiaUsuario");
    const fotoUsuario = document.getElementById("fotoUsuario");
    const quitarFotoUsuario = document.getElementById("quitarFotoUsuario");
    const rolUsuario = document.getElementById("rolUsuario");

    const campoContrasenaUsuario = document.getElementById("campoContrasenaUsuario");
    const contrasenaUsuario = document.getElementById("contrasenaUsuario");


    // =========================================
    // PETICIONES HTTP
    // =========================================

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
                mensaje = "Tu sesión ha expirado. Inicia sesión nuevamente.";
            }

            if (respuesta.status === 403) {
                mensaje = "No tienes permisos para realizar esta operación.";
            }

            if (respuesta.status === 409) {
                mensaje = resultado?.mensaje ||
                    "La operación entra en conflicto con otros registros.";
            }

            throw new Error(mensaje);
        }

        return resultado;
    }


    // =========================================
    // FUNCIONES GENERALES
    // =========================================

    function escaparHTML(valor) {

        return String(valor ?? "").replace(/[&<>"']/g, caracter => ({
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#039;"
        })[caracter]);

    }


    function abrirModal(modal) {

        window.Modales.abrir(modal);

    }


    function cerrarModal(modal) {

        window.Modales.cerrar(modal);

    }


    function obtenerIniciales(usuario) {

        const nombre = usuario.nombres || "";
        const apellido = usuario.apellidos || "";

        return (
            nombre.trim().charAt(0) +
            apellido.trim().charAt(0)
        ).toUpperCase() || "U";

    }


    function formatearFecha(fecha) {

        if (!fecha) return "No registrada";

        const partes = String(fecha).substring(0, 10).split("-");

        if (partes.length !== 3) {
            return fecha;
        }

        return `${partes[2]}/${partes[1]}/${partes[0]}`;

    }


    // =========================================
    // IDENTIFICAR USUARIO DE LA SESIÓN
    // =========================================

    async function cargarUsuarioActual() {

        try {

            const resultado = await realizarPeticion("/api/perfil");

            idUsuarioActual = Number(
                resultado.perfil.idUsuario
            );

        } catch (error) {

            console.error(
                "No se pudo identificar el usuario actual:",
                error
            );

        }

    }


    // =========================================
    // CARGAR USUARIOS DESDE SQL SERVER
    // =========================================

    async function cargarUsuarios() {

        try {

            usuarios = await realizarPeticion("/api/usuarios");

            usuarios = usuarios.map(usuario => ({
                ...usuario,

                id: usuario.id_usuario,

                nombre:
                    `${usuario.nombres ?? ""} ${usuario.apellidos ?? ""}`
                        .trim()
            }));

            renderizarUsuarios();

        } catch (error) {

            console.error("Error al cargar usuarios:", error);

            tablaUsuarios.innerHTML = `
                <tr>
                    <td colspan="5">
                        ${escaparHTML(error.message)}
                    </td>
                </tr>
            `;

        }

    }


    // =========================================
    // ESTADÍSTICAS
    // =========================================

    function actualizarResumen() {

        totalUsuarios.textContent = usuarios.length;

        totalCiudadanos.textContent = usuarios.filter(
            usuario => usuario.rol === "Ciudadano"
        ).length;

        totalAdministradores.textContent = usuarios.filter(
            usuario => usuario.rol === "Administrador"
        ).length;

    }


    // =========================================
    // BÚSQUEDA Y FILTROS
    // =========================================

    function obtenerUsuariosFiltrados() {

        const busqueda = buscarUsuario.value.trim().toLowerCase();
        const rolSeleccionado = filtroRol.value;

        return usuarios.filter(usuario => {

            const nombre = (usuario.nombre || "").toLowerCase();
            const correo = (usuario.correo || "").toLowerCase();
            const telefono = (usuario.telefono || "").toLowerCase();

            const coincideBusqueda =
                nombre.includes(busqueda) ||
                correo.includes(busqueda) ||
                telefono.includes(busqueda);

            const coincideRol =
                !rolSeleccionado ||
                usuario.rol === rolSeleccionado;

            return coincideBusqueda && coincideRol;

        });

    }


    // =========================================
    // RENDERIZAR TABLA
    // =========================================

    function renderizarUsuarios() {

        const filtrados = obtenerUsuariosFiltrados();

        if (filtrados.length === 0) {

            tablaUsuarios.innerHTML = "";

        } else {

            tablaUsuarios.innerHTML = filtrados.map(usuario => {

                const nombre = usuario.nombre || "Usuario";

                return `
                    <tr>

                        <td>
                            <div class="usuario-tabla">

                                <div class="avatar avatar-pequeno">
                                    ${escaparHTML(obtenerIniciales(usuario))}
                                </div>

                                <strong>
                                    ${escaparHTML(nombre)}
                                </strong>

                            </div>
                        </td>

                        <td>
                            ${escaparHTML(usuario.correo)}
                        </td>

                        <td>
                            ${escaparHTML(usuario.telefono || "No registrado")}
                        </td>

                        <td>
                            <span class="etiqueta-rol">
                                ${escaparHTML(usuario.rol || "Sin rol")}
                            </span>
                        </td>

                        <td>
                            <div class="acciones-tabla">

                                <button
                                    type="button"
                                    class="accion-btn"
                                    data-accion="detalle"
                                    data-id="${usuario.id}">
                                    Ver
                                </button>

                                <button
                                    type="button"
                                    class="accion-btn"
                                    data-accion="editar"
                                    data-id="${usuario.id}">
                                    Editar
                                </button>

                                <button
                                    type="button"
                                    class="accion-btn accion-eliminar"
                                    data-accion="eliminar"
                                    data-id="${usuario.id}"
                                    ${usuario.id === idUsuarioActual ? "disabled title='No puedes eliminar tu propia cuenta'" : ""}>
                                    Eliminar
                                </button>

                            </div>
                        </td>

                    </tr>
                `;

            }).join("");

        }

        mensajeVacio.hidden = filtrados.length !== 0;

        contadorUsuarios.textContent =
            `Mostrando ${filtrados.length} de ${usuarios.length} usuarios`;

        actualizarResumen();

    }


    // =========================================
    // LIMPIAR FORMULARIO
    // =========================================

    function limpiarFormulario() {

        formularioUsuario.reset();

        campoIdUsuario.value = "";

        rolUsuario.value = "Ciudadano";
        rolUsuario.disabled = false;

        contrasenaUsuario.value = "";
        contrasenaUsuario.required = false;

        if (quitarFotoUsuario) {
            quitarFotoUsuario.checked = false;
            quitarFotoUsuario.disabled = true;
        }

    }

    function normalizarDepartamento(valor) {
        return String(valor || "")
            .normalize("NFD")
            .replace(/[̀-ͯ]/g, "")
            .trim()
            .toLowerCase();
    }

    function seleccionarDepartamento(valor) {
        if (!valor) {
            departamentoUsuario.value = "";
            return;
        }

        const buscado = normalizarDepartamento(valor);
        const coincidencia = Array.from(departamentoUsuario.options)
            .find(opcion => normalizarDepartamento(opcion.value) === buscado);

        if (coincidencia) {
            departamentoUsuario.value = coincidencia.value;
            return;
        }

        const opcionHistorica = document.createElement("option");
        opcionHistorica.value = valor;
        opcionHistorica.textContent = `${valor} (fuera del catálogo)`;
        departamentoUsuario.appendChild(opcionHistorica);
        departamentoUsuario.value = valor;
    }

    async function cargarDepartamentos() {
        try {
            const departamentos = await realizarPeticion("/api/catalogos/departamentos");

            departamentos.forEach(departamento => {
                const opcion = document.createElement("option");
                opcion.value = departamento.nombre;
                opcion.textContent = departamento.nombre;
                departamentoUsuario.appendChild(opcion);
            });
        } catch (error) {
            console.warn("No fue posible cargar los departamentos:", error);
        }
    }


    // =========================================
    // CREAR USUARIO
    // =========================================

    function abrirNuevoUsuario() {

        limpiarFormulario();

        tituloModalUsuario.textContent = "Nuevo usuario";

        // El registro público y administrativo crea ciudadanos.
        rolUsuario.value = "Ciudadano";
        rolUsuario.disabled = true;

        campoContrasenaUsuario.hidden = false;
        contrasenaUsuario.required = true;

        abrirModal(modalUsuario);

    }


    // =========================================
    // EDITAR USUARIO
    // =========================================

    function editarUsuario(id) {

        const usuario = usuarios.find(
            item => item.id === Number(id)
        );

        if (!usuario) {
            alert("No se encontró el usuario.");
            return;
        }

        limpiarFormulario();

        tituloModalUsuario.textContent = "Editar usuario";

        campoIdUsuario.value = usuario.id;

        nombreUsuario.value = usuario.nombres ?? "";
        apellidoUsuario.value = usuario.apellidos ?? "";
        correoUsuario.value = usuario.correo ?? "";

        telefonoUsuario.value = usuario.telefono ?? "";
        seleccionarDepartamento(usuario.departamento);
        direccionUsuario.value = usuario.direccion ?? "";

        rolUsuario.value = usuario.rol || "Ciudadano";

        fotoUsuario.value = usuario.foto ?? "";

        if (quitarFotoUsuario) {
            quitarFotoUsuario.checked = false;
            quitarFotoUsuario.disabled = !usuario.foto;
        }
        biografiaUsuario.value = usuario.biografia ?? "";

        // La contraseña solo se solicita al crear una cuenta.
        campoContrasenaUsuario.hidden = true;
        contrasenaUsuario.required = false;
        contrasenaUsuario.value = "";

        // No permitir modificar el propio rol desde la interfaz.
        rolUsuario.disabled = usuario.id === idUsuarioActual;

        abrirModal(modalUsuario);

    }


    // =========================================
    // VER DETALLES
    // =========================================

    function verDetalleUsuario(id) {

        const usuario = usuarios.find(
            item => item.id === Number(id)
        );

        if (!usuario) {
            alert("No se encontró el usuario.");
            return;
        }

        const nombreCompleto =
            `${usuario.nombres || ""} ${usuario.apellidos || ""}`.trim();

        contenidoDetalleUsuario.innerHTML = `

            <div class="detalle-usuario">

                <div class="avatar avatar-detalle">
                    ${escaparHTML(obtenerIniciales(usuario))}
                </div>

                <h3>
                    ${escaparHTML(nombreCompleto)}
                </h3>

                <div class="detalle-fila">
                    <strong>Identificador:</strong>
                    <span>${usuario.id}</span>
                </div>

                <div class="detalle-fila">
                    <strong>Correo:</strong>
                    <span>${escaparHTML(usuario.correo)}</span>
                </div>

                <div class="detalle-fila">
                    <strong>Teléfono:</strong>
                    <span>${escaparHTML(usuario.telefono || "No registrado")}</span>
                </div>

                <div class="detalle-fila">
                    <strong>Departamento:</strong>
                    <span>${escaparHTML(usuario.departamento || "No registrado")}</span>
                </div>

                <div class="detalle-fila">
                    <strong>Dirección:</strong>
                    <span>${escaparHTML(usuario.direccion || "No registrada")}</span>
                </div>

                <div class="detalle-fila">
                    <strong>Rol:</strong>
                    <span>${escaparHTML(usuario.rol || "Sin rol")}</span>
                </div>

                <div class="detalle-fila">
                    <strong>Biografía:</strong>
                    <span>${escaparHTML(usuario.biografia || "Sin biografía")}</span>
                </div>

                <div class="detalle-fila">
                    <strong>Fecha de registro:</strong>
                    <span>${formatearFecha(usuario.fecha_registro)}</span>
                </div>

            </div>

        `;

        abrirModal(modalDetalleUsuario);

    }


    // =========================================
    // ELIMINAR USUARIO
    // =========================================

    async function eliminarUsuario(id) {

        const usuario = usuarios.find(
            item => item.id === Number(id)
        );

        if (!usuario) return;

        if (usuario.id === idUsuarioActual) {

            alert("No puedes eliminar tu propia cuenta desde el panel.");

            return;
        }

        const confirmar = await window.Modales.confirmar({
            titulo: "¿Eliminar al usuario?",
            mensaje: `Se eliminará la cuenta de ${usuario.nombre}. Esta acción no se puede deshacer.`,
            textoConfirmar: "Eliminar usuario"
        });

        if (!confirmar) return;

        try {

            const resultado = await realizarPeticion(
                `/api/usuarios/${id}`,
                {
                    method: "DELETE"
                }
            );

            alert(
                resultado.mensaje ||
                "Usuario eliminado correctamente."
            );

            await cargarUsuarios();

        } catch (error) {

            console.error("Error al eliminar usuario:", error);

            alert(error.message);

        }

    }


    // =========================================
    // CREAR Y ACTUALIZAR USUARIOS
    // =========================================

    formularioUsuario.addEventListener("submit", async evento => {

        evento.preventDefault();

        const nombres = nombreUsuario.value.trim();
        const apellidos = apellidoUsuario.value.trim();
        const correo = correoUsuario.value.trim();

        const idActual = campoIdUsuario.value
            ? Number(campoIdUsuario.value)
            : null;

        if (!nombres || !apellidos || !correo) {

            alert("Completa los nombres, apellidos y el correo electrónico.");

            return;
        }

        if (nombres.length > 50 || apellidos.length > 50) {

            alert("Los nombres y apellidos no pueden superar los 50 caracteres.");

            return;
        }

        if (correo.length > 100) {

            alert("El correo no puede superar los 100 caracteres.");

            return;
        }

        if (
            idActual === null &&
            contrasenaUsuario.value.length < 8
        ) {

            alert("La contraseña debe tener al menos 8 caracteres.");

            contrasenaUsuario.focus();

            return;
        }

        if (
            idActual !== null &&
            rolUsuario.disabled
        ) {
            // Conserva el rol que ya tiene el usuario actual.
        } else if (
            !["Ciudadano", "Administrador"].includes(rolUsuario.value)
        ) {

            alert("El rol seleccionado no es válido.");

            return;
        }

        const botonGuardar = formularioUsuario.querySelector(
            'button[type="submit"]'
        );

        botonGuardar.disabled = true;

        try {

            let resultado;

            if (idActual !== null) {

                // ACTUALIZAR USUARIO

                const datosUsuario = {

                    nombres,
                    apellidos,
                    correo,

                    telefono: telefonoUsuario.value.trim() || null,

                    departamento:
                        departamentoUsuario.value || null,

                    direccion:
                        direccionUsuario.value.trim() || null,

                    biografia:
                        biografiaUsuario.value.trim() || null,

                    foto: quitarFotoUsuario?.checked
                        ? null
                        : (fotoUsuario.value.trim() || null),

                    rol: rolUsuario.value

                };

                resultado = await realizarPeticion(
                    `/api/usuarios/${idActual}`,
                    {
                        method: "PUT",
                        body: JSON.stringify(datosUsuario)
                    }
                );

            } else {

                // CREAR USUARIO

                const datosUsuario = {

                    nombres,
                    apellidos,
                    correo,

                    telefono: telefonoUsuario.value.trim() || null,

                    departamento:
                        departamentoUsuario.value || null,

                    direccion:
                        direccionUsuario.value.trim() || null,

                    biografia:
                        biografiaUsuario.value.trim() || null,

                    contrasena: contrasenaUsuario.value

                };

                resultado = await realizarPeticion(
                    "/api/usuarios",
                    {
                        method: "POST",
                        body: JSON.stringify(datosUsuario)
                    }
                );

            }

            cerrarModal(modalUsuario);

            limpiarFormulario();

            await cargarUsuarios();

            alert(
                resultado.mensaje ||
                (
                    idActual !== null
                        ? "Usuario actualizado correctamente."
                        : "Usuario creado correctamente."
                )
            );

        } catch (error) {

            console.error("Error al guardar usuario:", error);

            alert(error.message);

        } finally {

            botonGuardar.disabled = false;

        }

    });


    // =========================================
    // EVENTOS DE BOTONES
    // =========================================

    btnNuevoUsuario.addEventListener(
        "click",
        abrirNuevoUsuario
    );

    cerrarModalUsuario.addEventListener("click", () => {
        cerrarModal(modalUsuario);
    });

    cancelarUsuario.addEventListener("click", () => {
        cerrarModal(modalUsuario);
        limpiarFormulario();
    });

    cerrarDetalleUsuario.addEventListener("click", () => {
        cerrarModal(modalDetalleUsuario);
    });

    cerrarDetalleBoton.addEventListener("click", () => {
        cerrarModal(modalDetalleUsuario);
    });


    // =========================================
    // BÚSQUEDA Y FILTROS
    // =========================================

    buscarUsuario.addEventListener(
        "input",
        renderizarUsuarios
    );

    filtroRol.addEventListener(
        "change",
        renderizarUsuarios
    );


    // =========================================
    // EVENTOS DE LA TABLA
    // =========================================

    tablaUsuarios.addEventListener("click", evento => {

        const boton = evento.target.closest(
            "button[data-accion]"
        );

        if (!boton) return;

        const id = Number(boton.dataset.id);
        const accion = boton.dataset.accion;

        if (accion === "detalle") {
            verDetalleUsuario(id);
        }

        if (accion === "editar") {
            editarUsuario(id);
        }

        if (accion === "eliminar") {
            eliminarUsuario(id);
        }

    });


    // =========================================
    // INICIALIZACIÓN
    // =========================================

    async function inicializarUsuarios() {

        await cargarDepartamentos();
        await cargarUsuarioActual();
        await cargarUsuarios();

    }

    inicializarUsuarios();

});
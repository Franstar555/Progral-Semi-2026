"use strict";

const formRegistro = document.getElementById("formRegistro");

const nombres = document.getElementById("nombres");
const apellidos = document.getElementById("apellidos");
const correoRegistro = document.getElementById("correoRegistro");
const telefono = document.getElementById("telefono");
const claveRegistro = document.getElementById("claveRegistro");
const confirmarClave = document.getElementById("confirmarClave");
const departamentoRegistro = document.getElementById("departamentoRegistro");

// Catálogo oficial de departamentos (usado por las recomendaciones).
async function cargarDepartamentos() {
    if (!departamentoRegistro) return;

    try {
        const respuesta = await fetch("/api/catalogos/departamentos", {
            headers: { Accept: "application/json" },
            credentials: "same-origin"
        });

        if (!respuesta.ok) return;

        const departamentos = await respuesta.json();

        departamentos.forEach(departamento => {
            const opcion = document.createElement("option");
            opcion.value = departamento.nombre;
            opcion.textContent = departamento.nombre;
            departamentoRegistro.appendChild(opcion);
        });
    } catch (error) {
        console.warn("No fue posible cargar los departamentos:", error);
    }
}

cargarDepartamentos();

const mensajeRegistro = document.getElementById("mensajeRegistro");

const botonRegistro = formRegistro.querySelector(
    'button[type="submit"]'
);

let registroEnProceso = false;

function mostrarMensaje(mensaje, tipo = "error") {

    mensajeRegistro.textContent = mensaje;

    mensajeRegistro.style.color =
        tipo === "exito" ? "#218838" : "#c0392b";
}

formRegistro.addEventListener("submit", async (evento) => {

    evento.preventDefault();

    // Evitar solicitudes duplicadas.
    if (registroEnProceso) return;

    mensajeRegistro.textContent = "";

    const datosUsuario = {
        nombres: nombres.value.trim(),
        apellidos: apellidos.value.trim(),
        correo: correoRegistro.value.trim(),
        telefono: telefono.value.trim(),
        departamento: departamentoRegistro?.value || null,
        contrasena: claveRegistro.value
    };

    // Validar campos después de eliminar espacios.
    if (
        !datosUsuario.nombres ||
        !datosUsuario.apellidos ||
        !datosUsuario.correo ||
        !datosUsuario.telefono ||
        !datosUsuario.contrasena
    ) {
        mostrarMensaje(
            "Completa todos los campos obligatorios."
        );

        return;
    }

    // Verificar que las contraseñas coincidan.
    if (datosUsuario.contrasena !== confirmarClave.value) {

        mostrarMensaje(
            "Las contraseñas no coinciden."
        );

        confirmarClave.focus();
        return;
    }

    // Verificar el límite de BCrypt en bytes UTF-8.
    const bytesContrasena = new TextEncoder()
        .encode(datosUsuario.contrasena).length;

    if (bytesContrasena > 72) {

        mostrarMensaje(
            "La contraseña no puede superar los 72 bytes."
        );

        claveRegistro.focus();
        return;
    }

    // Validar teléfono.
    if (
        datosUsuario.telefono.length < 8 ||
        datosUsuario.telefono.length > 15 ||
        !/\d/.test(datosUsuario.telefono) ||
        !/^[0-9+() -]+$/.test(datosUsuario.telefono)
    ) {

        mostrarMensaje(
            "Introduce un teléfono válido de entre 8 y 15 caracteres."
        );

        telefono.focus();
        return;
    }

    registroEnProceso = true;

    botonRegistro.disabled = true;
    botonRegistro.textContent = "Creando cuenta...";
    formRegistro.setAttribute("aria-busy", "true");

    let registroExitoso = false;

    try {

        const respuesta = await fetch("/api/usuarios", {
            method: "POST",

            credentials: "same-origin",

            headers: {
                "Content-Type": "application/json",
                "Accept": "application/json"
            },

            body: JSON.stringify(datosUsuario)
        });

        // Leer la respuesta sin asumir que siempre contiene JSON.
        const textoRespuesta = await respuesta.text();

        let resultado = {};

        if (textoRespuesta) {

            try {
                resultado = JSON.parse(textoRespuesta);
            } catch {
                resultado = {};
            }
        }

        // Gestionar errores HTTP.
        if (!respuesta.ok) {

            const mensajeServidor =
                resultado.mensaje ||
                resultado.detail ||
                resultado.title;

            if (respuesta.status === 409) {

                throw new Error(
                    mensajeServidor ||
                    "Ese correo ya está registrado."
                );
            }

            if (respuesta.status === 400) {

                throw new Error(
                    mensajeServidor ||
                    "Los datos enviados no son válidos."
                );
            }

            if (respuesta.status >= 500) {

                throw new Error(
                    mensajeServidor ||
                    "Ocurrió un problema en el servidor. Inténtalo nuevamente."
                );
            }

            throw new Error(
                mensajeServidor ||
                `No se pudo crear la cuenta. Código: ${respuesta.status}.`
            );
        }

        // Registro exitoso.
        registroExitoso = true;

        mostrarMensaje(
            resultado.mensaje ||
            "¡Cuenta creada correctamente! Redirigiendo al inicio de sesión...",
            "exito"
        );

        formRegistro.reset();

        setTimeout(() => {
            window.location.href = "/";
        }, 1800);

    } catch (error) {

        console.error("Error durante el registro:", error);

        mostrarMensaje(
            error instanceof TypeError
                ? "No se pudo conectar con el servidor. Comprueba tu conexión."
                : error.message || "No fue posible completar el registro."
        );

    } finally {

        if (!registroExitoso) {

            registroEnProceso = false;

            botonRegistro.disabled = false;
            botonRegistro.innerHTML =
                'Crear cuenta <span aria-hidden="true">→</span>';

            formRegistro.removeAttribute("aria-busy");
        }
    }
});
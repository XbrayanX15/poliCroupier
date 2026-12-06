document.addEventListener("submit", evento => {
    const formulario = evento.target;
    if (!(formulario instanceof HTMLFormElement) || formulario.method.toLowerCase() !== "post" || evento.defaultPrevented) return;
    const boton = evento.submitter;
    const confirmacion = boton?.dataset.confirmacion || formulario.dataset.confirmacion;
    if (confirmacion && !window.confirm(confirmacion)) {
        evento.preventDefault();
        return;
    }
    if (formulario.getAttribute("aria-busy") === "true") {
        evento.preventDefault();
        return;
    }
    formulario.classList.add("ui-confirmacion");
    formulario.setAttribute("aria-busy", "true");
});

window.addEventListener("pageshow", () => {
    for (const formulario of document.querySelectorAll("form[aria-busy=true]")) formulario.removeAttribute("aria-busy");
});

const paginaActual = new URL(window.location.href);
const navegacionCompacta = window.matchMedia("(max-width: 760px)");
function ajustarMenus() {
    for (const menu of document.querySelectorAll(".pc-menu-adaptable")) {
        menu.open = !navegacionCompacta.matches;
    }
}
ajustarMenus();
navegacionCompacta.addEventListener("change", ajustarMenus);

function rutaComparable(url) {
    const [controlador, accion, ...parametros] = url.pathname.toLowerCase().split("/").filter(Boolean);
    return [controlador || "mercado", accion || "inicio", ...parametros].join("/");
}
if (paginaActual.hash === "#configuracion-comercial") {
    const configuracion = document.getElementById("configuracion-comercial");
    if (configuracion) configuracion.open = true;
}
for (const enlace of document.querySelectorAll(".panel-menu a, .mercado-cabecera nav a, .pc-cuenta a, .pc-menu-personal a, .pc-nav-movil a")) {
    const paginaEnlace = new URL(enlace.href);
    if (rutaComparable(paginaEnlace) === rutaComparable(paginaActual)
        && (!paginaEnlace.hash || paginaEnlace.hash === paginaActual.hash)
        && [...paginaEnlace.searchParams].every(([clave, valor]) => paginaActual.searchParams.get(clave) === valor)
        && ![...paginaActual.searchParams].some(([clave]) => ["modalidad", "bandeja"].includes(clave) && !paginaEnlace.searchParams.has(clave))) {
        enlace.setAttribute("aria-current", "page");
    }
}

const navegacionMercado = document.querySelector(".mercado-cabecera nav");
if (navegacionMercado && !navegacionMercado.querySelector("[aria-current]")) {
    const [, controlador, accion] = paginaActual.pathname.toLowerCase().split("/");
        const contexto = controlador === "deportes" ? "deportes"
        : controlador === "mercado" && ["articulo", "catalogo", "publicar"].includes(accion)
            ? navegacionMercado.dataset.modalidad === "2" || paginaActual.searchParams.get("modalidad") === "2"
                ? "subastas" : "mercado"
            : null;
    if (contexto) navegacionMercado.querySelector(`[data-contexto="${contexto}"]`)?.setAttribute("aria-current", "location");
}

const navegacionPersonal = document.querySelector(".panel-menu");
if (navegacionPersonal && !navegacionPersonal.querySelector("[aria-current]")) {
    const [, controlador, accion] = paginaActual.pathname.toLowerCase().split("/");
    const detalleDeTrabajo = ["cuentas", "auditoria", "operaciones", "publicaciones", "deportes"].includes(controlador)
        || (controlador === "reportes" && accion === "detalle");
    if (detalleDeTrabajo) {
        const seccion = Array.from(navegacionPersonal.querySelectorAll("a")).find(enlace =>
            new URL(enlace.href).pathname.toLowerCase().split("/")[1] === controlador);
        seccion?.setAttribute("aria-current", "location");
    }
}

for (const menu of document.querySelectorAll(".pc-perfil-menu")) {
    document.addEventListener("click", evento => {
        if (!menu.contains(evento.target)) menu.open = false;
    });
    menu.addEventListener("focusout", evento => {
        if (evento.relatedTarget && !menu.contains(evento.relatedTarget)) menu.open = false;
    });
    menu.addEventListener("keydown", evento => {
        if (evento.key === "Escape" && menu.open) {
            evento.preventDefault();
            menu.open = false;
            menu.querySelector("summary").focus();
        }
    });
}
const barraMovil = document.querySelector(".pc-nav-movil");
if (barraMovil && !barraMovil.querySelector("[aria-current]")) {
    const [, area, accion] = paginaActual.pathname.toLowerCase().split("/");
    const seccion = area === "deportes" ? "deportes"
        : area === "mercado" && ["articulo", "catalogo"].includes(accion) ? "explorar" : null;
    if (seccion) barraMovil.querySelector(`[data-contexto="${seccion}"]`)?.setAttribute("aria-current", "location");
}

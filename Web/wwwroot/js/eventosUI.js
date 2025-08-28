import { map, config} from './main.js'
import { apiRango, obtenerGraf, CsvRango, getTodaLista } from './api.js'
import { pintarLineas, pintarPuntos, limpiarMapa } from './mapa.js'
import { mostrarMedia, cambiarLeyenda } from './funciones.js'
import { deleteSeg, guardarSeg, getSeg } from './apiSeg.js'
import { deletePOI, guardarPOI, getPOI } from './apiPOI.js'

export function eventosUI() {
    //Variable para las funciones
    const radios = document.querySelectorAll('input[name="rangoFecha"]');
    const fechaI = document.getElementById("fechaInicio");
    const fechaF = document.getElementById("fechaFin");
    const btn = document.getElementById("btnFiltrar");
    const checkRuta = document.getElementById("checkMediaRuta")
    const dropMuestras = document.getElementById("medidasDrop");
    const btnCsv = document.getElementById("btnCsv");
    const btnCrear = document.getElementById("btnCrear");
    const btnGuardar = document.getElementById("btnGuardar");
    const btnBorrar = document.getElementById("btnBorrar");
    const dropModo = document.getElementById("modoDrop");
    const visDrop = document.getElementById("visDrop");
    const formNombre = document.getElementById("formNombre")
    const loader = document.getElementById("loader");
    const loaderback = document.getElementById("loaderback")
    const linea = document.getElementById("LineGraph")
    const stack = document.getElementById("StackGraph")

    //Listener de los radioButton, cambia las fechas según el boton
    radios.forEach(radio => {
        radio.addEventListener('change', () => {
            const hoy = new Date();
            hoy.setDate(hoy.getDate())
            if (radio.checked) {
                if (radio.value === "Hoy") {
                    //Si el valor es hoy, el rango es solo este día
                    fechaI.valueAsDate = hoy;
                    fechaF.valueAsDate = hoy;
                } else if (radio.value === "Semana") {
                    //Si el valor es Semana, ponemos los últimos 7 días contando hoy
                    fechaF.valueAsDate = hoy;
                    hoy.setDate(hoy.getDate() - 6);
                    fechaI.valueAsDate = hoy;
                } else if (radio.value === "Mes") {
                    //Si el valor Mes, ponemos los último 30 días contando hoy
                    fechaF.valueAsDate = hoy;
                    hoy.setDate(hoy.getDate() - 29);
                    fechaI.valueAsDate = hoy;
                }
            }
        });
    });

    //Listener de las fechas, si se pone manual una fecha se desmarcan los radioButton
    //El de fechaFin
    fechaF.addEventListener('input', () => {
        // Desmarcar todos los radios
        radios.forEach(radio => {
            radio.checked = false;
        });
    });
    //El de fechaInicio
    fechaI.addEventListener('input', () => {
        // Desmarcar todos los radios
        radios.forEach(radio => {
            radio.checked = false;
        });
    });

    //Listener del btn, cuando se hace click recoge los datos en la fecha indicada y los pinta
    btn.addEventListener("click", () => {
        //obtenemos fecha de inicio y de fin del periodo a mostrar
        const fechaInicio = fechaI.value;
        const fechaFin = fechaF.value;
        //Comprobamos que hayan puesto fechas en ambos sitios
        if (!fechaInicio || !fechaFin) {
            //No pusieron, mostramos el error y retornamos
            window.alert("Indique una fecha por favor.")
            return;
        }
        loader.style.display = "block";
        loaderback.style.display = "block";
        switch (dropModo.value) {
            case "puntos":
                //Obtenemos los puntos de ese periodo
                apiRango(fechaInicio, fechaFin);
                obtenerGraf(fechaInicio, fechaFin);
                break;
            case "segmentos":
                // Puntos del segmento
                getSeg(fechaInicio,fechaFin,visDrop.value)
                break;
            case "POIs":
                // Puntos del POI
                getPOI(fechaInicio,fechaFin,visDrop.value)
                break;
            default:
                window.alert("The last wall of humanity has fallen")
        }
        loader.style.display = "none";
        loaderback.style.display = "none";
    });

    //Listener del btnCsv, cuando se hace click recoge los datos de fecha y saca el Csv con los datos de ese periodo
    btnCsv.addEventListener("click", () => {
        //Obtenemos las fecha de inicio del periodo
        const fechaInicio = fechaI.value;
        const fechaFin = fechaF.value;
        //Comprobamos que hayan puesto fechas en ambos sitios
        if (!fechaInicio || !fechaFin) {
            //No pusieron, mostramos el error y retornamos
            window.alert("Indique una fecha por favor.")
            return;
        } 
        switch (dropModo.value) {
            case "puntos":
                //Obtenemos los puntos de ese periodo
                CsvRango("puntos","a",fechaInicio, fechaFin)
                break
            case "segmentos":
                CsvRango("segmentos", visDrop.value, fechaInicio, fechaFin)
                break
            case "POIs":
                CsvRango("POIs", visDrop.value, fechaInicio, fechaFin)
                break
            default:
                window.alert("The world is coming to an end")
        }
        
    })
    //Listener del checkbox, pinta o quita la linea segun se cheque
    checkRuta.addEventListener('change', () => {
        //Comprobamos si esta checkeado
        if (checkRuta.checked) {
            // Pintar líneas y puntos
            pintarLineas();
            pintarPuntos();
            //Si no está checkeado
        } else {
            // Quitar capa linea y ocultar el div
            if (map.getLayer('linea')) {
                map.removeLayer('linea');
            }
        }
        //Mostramos o quitamos la media de la linea
        mostrarMedia();
    });
    //Listener del dropdown, cambia los limites de la escala según la muestra y pinta los datos nuevos
    dropMuestras.addEventListener('change', () => {
        //Cambiamos la tabla global por la nueva elegida
        config.tabla = dropMuestras.value
        //Cogemos los valores de fecha
        const fechaInicio = fechaI.value;
        const fechaFin = fechaF.value;
        //Cambiamos los limites de la escala
        switch (config.tabla) {
            case "nivson":
                config.limites = [60, 80, 90, 110, 130];
                config.unidad = "dB";
                break;
            case "p10":
                config.limites = [20, 40, 50, 100, 150];
                config.unidad = "ug/m^3";
                break;
            case "no2":
                config.limites = [40, 90, 120, 230, 340];
                config.unidad = "ug/m^3";
                break;
            case "p25":
                config.limites = [10, 20, 25, 50, 75];
                config.unidad = "ug/m^3";
                break;
        }
        //Cambiamos la lyenda con los nuevos límites
        cambiarLeyenda();
        //Comprobamos que hayan puesto fechas en ambos sitios
        if (!fechaInicio || !fechaFin) {
            //No pusieron fecha mostramos los datos de hoy
            var hoy = new Date();
            const hoyFecha = hoy.toISOString().slice(0, 10);
            apiRango(hoyFecha, hoyFecha)
            obtenerGraf(hoyFecha, hoyFecha)
        } else {
            //Si pusieron fecha, mostramos los datos de ese rango
            //Obtenemos los puntos de ese periodo
            apiRango(fechaInicio, fechaFin);
            obtenerGraf(fechaInicio, fechaFin)
        }
    });
    // Listener del dropdownm para el modo de visualización
    dropModo.addEventListener('change', () => {
        const valor = dropModo.value;
        const divSegPOI = document.getElementById("divSegPOI")
        const formNombre = document.getElementById("formNombre");
        //Dependiendo de que valor mostramos u ocultamos x divs
        switch (valor) {
            case "puntos":
                divSegPOI.style.display = 'none'
                desactivarCrear();
                // Activamos el checkMedia
                checkRuta.disabled = false;
                // Limpiamos el mapa de posibles cosas que haya
                limpiarMapa();
                break;
            case "segmentos":
                divSegPOI.style.display = 'block'
                desactivarCrear();
                // Desactivamos el check de la media y quitamos el div si esta
                checkRuta.disabled = true;
                checkRuta.checked = false;
                linea.style.display = "none"
                mostrarMedia();
                // Obtenemos la lista
                getTodaLista("segmentos")
                break;
            case "POIs":
                divSegPOI.style.display = 'block'
                desactivarCrear();
                // Desactivamos el check de la media y quitamos el div si esta
                checkRuta.disabled = true;
                checkRuta.checked = false;
                linea.style.display = "none"
                mostrarMedia();
                // Obtenemos la lista
                getTodaLista("pois")
                break;
        }
    });
    //Listener del boton para crear rutas y POIs
    btnCrear.addEventListener('click', () => {
        if (config.boolCrear) {
            desactivarCrear();
        } else {
            activarCrear();
        }
    })
    //Listener del boton de borrar
    btnBorrar.addEventListener('click', () => {
        if (config.boolCrear) {
            // Limpiamos el segmento o POIs
            switch (dropModo.value) {
                case "segmentos":
                    // Caso de segmentos, vaciar la lista y quitar los puntos que se hayan dibujado en el mapa
                    config.listaBBox = [];
                    config.geoJSONFiltrado = null;
                    config.numFiltros = 0;
                    map.removeLayer('BBox');
                    break;
                case "POIs":
                    // Caso de POIs, quitar el marcador que salga en el mapa
                    config.poi.remove();
                    config.poi = null;
                    break;
                default:
                    window.alert("You shouldn't be here.")
            }
        } else {
            var nombre = visDrop.value
            switch (dropModo.value) {
                case "segmentos":                    
                    deleteSeg(nombre);
                    getTodaLista("segmentos")
                    break;
                case "POIs":
                    deletePOI(nombre);
                    getTodaLista("pois")
                    break;
                default:
                    window.alert("The forbidden door has been open.")
            }
        }
    })
    btnGuardar.addEventListener('click', async () => {
        if (!config.boolCrear) {
            console.error("Error: No se puede guardar sin estar en modo Crear")
        } else {
            var nombre = formNombre.value;
            if (nombre === null || nombre === "") {
                window.alert("Por favor, indique un nombre válido");
                return; // detenemos ejecución
            }
            if (config.listaNombres.includes(nombre)) {
                window.alert("No se puede guardar: el nombre ya existe.");
                return; // detenemos ejecución
            }
            loader.style.display = "block";
            loaderback.style.display = "block";
            switch (dropModo.value) {
                case "segmentos":
                    await guardarSeg(nombre);
                    desactivarCrear();                    
                    break;
                case "POIs":
                    await guardarPOI(nombre);
                    desactivarCrear();
                    break;
                default:
                    window.alert("The chamber of secrets will be revealed soon enough")
            }
            loader.style.display = "none";
            loaderback.style.display = "none";
            await getTodaLista(dropModo.value);
        }
    })
}

function desactivarCrear() {
    // Cambiamos los nombres de los botones
    btnCrear.textContent = "Crear"
    btnBorrar.textContent = "Borrar"
    // Cambiamos los booleanos
    config.boolCrear = false
    btnGuardar.disabled = true;
    formNombre.disabled = true;
    visDrop.disabled = false;
    formNombre.value = "";
    // Limpiamos el mapa de posibles dibujos que se hayan quedado
    limpiarMapa();
}
function activarCrear() {
    // Cambiamos los nombres de los divs
    btnCrear.textContent = "Cerrar"
    btnBorrar.textContent = "Limpiar"
    // Cambiamos los booleanos
    config.boolCrear = true;
    btnGuardar.disabled = false;
    formNombre.disabled = false;
    visDrop.disabled = true;
    formNombre.value = "";
    // Limpiamos el mapa de puntos que haya dibujados
    limpiarMapa();
}
import { map,config } from './main.js'
import { actualizarSource, pintarLineas, pintarPuntos } from './mapa.js'
import { mostrarMedia, minMaxVelYValor, cambiarMaxYMin } from './funciones.js'

//Función que hace fetch de los puntos en el rango de tiempo indicado
export function apiRango(fechaInicio, fechaFin) {
    // Obtenemos div para la media
    const checkRuta = document.getElementById("checkMediaRuta")
    // Sacamos lso valores para el filtro
    const [minVal, maxVal, minVel, maxVel] = minMaxVelYValor();
    if (minVal > maxVal || minVel > maxVel) {
        window.alert("Establezca un rango válido para el filtrado");
        return;
    }
    // Hacemos el fetch para obtener los puntos en el rango temporal
    fetch(`${config.apiUrl}/api/Data/${config.tabla}?inicio=${fechaInicio}&fin=${fechaFin}&minVa=${minVal}&maxVa=${maxVal}&minVe=${minVel}&maxVe=${maxVel}`)
        .then(async res => {
            if (!res.ok) {
                if (res.status === 500) {
                    window.alert("No hay conexión con la base de datos.\nInténtelo más tarde.");
                } 
                // Detener aquí para que no siga con el flujo normal
                throw new Error(`HTTP error ${res.status}`);
            }
            return res.json(); // solo si fue todo bien
        })
        .then(geojson => {
            // Guardamos el geoJSON para filtros posteriores y reseteamos el numero
            config.geoJSONOG = geojson;
            config.geoJSONFiltrado = null;
            config.numFiltros = 0;
            // Añadir la fuente al mapa
            actualizarSource('puntos', geojson);
            // Activar checkbox de la media
            checkRuta.disabled = false;
            // Quitamos el loader ya que obtenimos puntos
            loader.style.display = "none";
            loaderback.style.display = "none";
            //Pintar lineas y puntos si toca
            if (checkRuta.checked) {
                pintarLineas();
                mostrarMedia();
            } else {
                // Quitar capa linea si existe
                if (map.getLayer('linea')) {
                    map.removeLayer('linea');
                }
                mostrarMedia();  // también ocultar el div si no está checkeado
            }
            // Pintamos siempre los puntos
            pintarPuntos();
            // Centrar el mapa y hacer zoom
            map.flyTo({
                center: [-4.725022, 41.652911],
                zoom: 15.5,
                essential: true
            });
        })
        .catch(err => {
            console.error('Error al cargar puntos desde la API:', err);
            // Quitamos el loader ya que hubo un error durante el fetch
        });
    // Despues de obtener los puntos se obtiene el máximo y mínimo en ese mismo rango
    mostrarMaxYMin("Data","",fechaInicio, fechaFin);
}
// Función que hace fetch para obtener el máximo y mínimo que haya en el rango que se le indica
export function mostrarMaxYMin(tipo,nombre,fechaInicio, fechaFin) {
    const [minVal, maxVal, miniVel, maxiVel] = minMaxVelYValor();
    if (minVal > maxVal || miniVel > maxiVel) {
        window.alert("Establezca un rango válido para el filtrado");
        return;
    }
    // Hacemos fetch para obtener el más y min de la tabla en el rango temporal
    fetch(`${config.apiUrl}/api/${tipo}/${config.tabla}/Max?nombre=${nombre}&inicio=${fechaInicio}&fin=${fechaFin}&minVa=${minVal}&maxVa=${maxVal}&minVe=${miniVel}&maxVe=${maxiVel}`)
        .then(async res => {
            if (!res.ok) {
                if (res.status === 500) {
                    window.alert("No hay conexión con la base de datos.\nInténtelo más tarde.");
                }
                // Detener aquí para que no siga con el flujo normal
                throw new Error(`HTTP error ${res.status}`);
            }
            return res.json(); // solo si fue todo bien
        })
        .then(data => {
            // Guardamos el max y el min de la data obtenida
            const max = data.max;
            const min = data.min;
            cambiarMaxYMin(max,min)
        })
        .catch(err => {
            console.error('Error al obtener maximos y mínimos:', err);
        });
}
// Función que obtiene lás imagenes de las graficas en el rango de fechas indicado
export function obtenerGraf(fechaInicio, fechaFin) {
    // Obtenemos los div donde se desplegan las gráficas
    const linea = document.getElementById("LineGraph")
    const stack = document.getElementById("StackGraph")
    // Primer fetch para obtener la grafica de la linea
    fetch(`${config.apiUrl}/api/grafica/${config.tabla}?inicio=${fechaInicio}&fin=${fechaFin}`)
        .then(async res => {
            if (!res.ok) {
                if (res.status === 500) {
                    window.alert("No hay conexión con la base de datos.\nInténtelo más tarde.");
                }
                // Detener aquí para que no siga con el flujo normal
                throw new Error(`HTTP error ${res.status}`);
            }
            return res.json(); // solo si fue todo bien
        })
        .then(data => {
            // Si obtenemos info ponemos la imagen
            linea.src = data.imageBase64
        })
        .catch(err => {
            console.error('Error al obtener la gráfica de la linea:', err);
        });
    // Segundo fetch para obtener la gráfica de barras
    fetch(`${config.apiUrl}/api/grafica/${config.tabla}/Stack?inicio=${fechaInicio}&fin=${fechaFin}`)
        .then(res => res.json())
        .then(data => {
            // Si obtenemos info ponemos la imagen
            stack.src = data.imageBase64
        })
        .catch(err => {
            console.error('Error al obtener la gráfica con el acumulado:', err);
        });
    linea.style.display = "block"
    stack.style.display = "block"
}

export function CsvRango(tipo, nombre, fechaInicio, fechaFin) {
    const [minVal, maxVal, miniVel, maxiVel] = minMaxVelYValor();
    if (minVal > maxVal || miniVel > maxiVel) {
        window.alert("Establezca un rango válido para el filtrado");
        return;
    }
    //Hacemos el fetch para los datos
    fetch(`${config.apiUrl}/api/Csv/${tipo}?nombre=${nombre}&inicio=${fechaInicio}&fin=${fechaFin}&minVe=${miniVel}&maxVe=${maxiVel}`)
        .then(response => {
            if (!response.ok) {
                if (res.status === 500) {
                    window.alert("No hay conexión con la base de datos.\nInténtelo más tarde.");
                }
                throw new Error('Error al obtener el archivo CSV');
            }
            return response.blob(); // Obtener el contenido como archivo binario (Blob)
        })
        .then(blob => {
            // Crear un enlace temporal
            const urlDescarga = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = urlDescarga;
            a.download = `${tipo}-${nombre}-${fechaInicio}-${fechaFin}`; // Nombre del archivo que se descargará
            document.body.appendChild(a);
            a.click();
            a.remove();
            window.URL.revokeObjectURL(urlDescarga);
        })
        .catch(error => {
            console.error('Hubo un problema al descargar el CSV:', error);
        });
}

export async function getTodaLista(tabla) {
    try {
        const response = await fetch(`${config.apiUrl}/api/interes?opcion=${tabla}`);

        if (!response.ok) {
            throw new Error(`Error HTTP: ${response.status}`);
        }

        config.listanombres = await response.json(); // array de strings

        const lista = document.getElementById("visDrop");

        lista.innerHTML = "";

        if (config.listanombres.length === 0) {
            const option = document.createElement("option");
            option.textContent = "No hay opciones";
            option.disabled = true;
            option.selected = true;
            lista.appendChild(option);
        } else {
            config.listanombres.forEach(nombre => {
                const option = document.createElement("option");
                option.value = nombre;
                option.textContent = nombre;
                lista.appendChild(option);
            });

            // 🔹 Seleccionar la primera opción por defecto
            lista.selectedIndex = 0;
        }

    } catch (error) {
        console.error("Error en la petición:", error);
    }
}

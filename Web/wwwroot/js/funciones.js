import { map,config } from './main.js'
// Función que quita o muestra el div con el valor de la media
export function mostrarMedia() {
    // Obtenemos los divs necesarios para la media
    const valorLineaDiv = document.getElementById("valorLinea")
    const checkRuta = document.getElementById("checkMediaRuta")
    // Si el checkbox está marcado y habilitado mostramos el div
    if (checkRuta.checked && !checkRuta.disabled) {
        // Obtener el source de 'puntos'
        const source = map.getSource('puntos');
        if (source) {
            // Obtenemos la data del source
            const data = source._data;
            // Buscar la primera feature de tipo LineString para sacar su valor
            const lineaFeature = data.features.find(f => f.geometry.type === 'LineString');
            // Si hay linea mostramos el valor
            if (lineaFeature) {
                const valor = lineaFeature.properties.valor;
                valorLineaDiv.textContent = `Media de la ruta: ${valor} ${config.unidad}`;
                valorLineaDiv.style.display = 'block';
                // Si no hay, lo decimos
            } else {
                valorLineaDiv.textContent = 'No hay línea para mostrar media.';
                valorLineaDiv.style.display = 'block';
            }
        }
    }
    // Si el checkbox no esta checkeado o está deshabilitado quitamos el div
    else {
        valorLineaDiv.style.display = "none";
    }

}
//Función que obtiene el máximo y minimo de los filtros de velocidad y valor
export function minMaxVelYValor() {
    const f_velMin = document.getElementById("formVelMin")
    const f_velMax = document.getElementById("formVelMax")
    const f_valMin = document.getElementById("formValorMin")
    const f_valMax = document.getElementById("formValorMax")
    // Sacamos máx y mínimo de los valores para el filtro
    if (f_velMin.value === "" || isNaN(f_velMin.value)) {
        var minVel = 0
    } else {
        var minVel = Number(f_velMin.value)
    }
    if (f_velMax.value === "" || isNaN(f_velMax.value)) {
        var maxVel = 1000
    } else {
        var maxVel = Number(f_velMax.value)
    }
    if (f_valMin.value === "" || isNaN(f_valMin.value)) {
        var minVal = 0
    } else {
        var minVal = Number(f_valMin.value)
    }
    if (f_valMax.value === "" || isNaN(f_valMax.value)) {
        var maxVal = 999999999
    } else {
        var maxVal = Number(f_valMax.value)
    }
    return [minVal,maxVal,minVel,maxVel]
}
// Función que cambia la información que aparece en la leyenda en función de la tabla
export function cambiarLeyenda() {
    document.getElementById("leyenda-1").parentElement.childNodes[1].textContent = ` Valor < ${config.limites[0]} ${config.unidad}`;
    document.getElementById("leyenda-2").parentElement.childNodes[1].textContent = ` Valor < ${config.limites[1]} ${config.unidad}`;
    document.getElementById("leyenda-3").parentElement.childNodes[1].textContent = ` Valor < ${config.limites[2]} ${config.unidad}`;
    document.getElementById("leyenda-4").parentElement.childNodes[1].textContent = ` Valor < ${config.limites[3]} ${config.unidad}`;
    document.getElementById("leyenda-5").parentElement.childNodes[1].textContent = ` Valor < ${config.limites[4]} ${config.unidad}`;
    document.getElementById("leyenda-6").parentElement.childNodes[1].textContent = ` Valor ≥ ${config.limites[4]} ${config.unidad}`;
}
// Función para cambiar los div del Máximo y Mínimo
export function cambiarMaxYMin(max,min) {
    // Obtenemos los div para mostrar la informacion de máximos y mínimos
    // Divs del valor
    const maxV = document.getElementById("ValueMax");
    const minV = document.getElementById("ValueMin");
    //Divs de la velocidad
    const maxVel = document.getElementById("VelMax");
    const minVel = document.getElementById("VelMin");
    // Divs del dia
    const maxD = document.getElementById("DiaMax");
    const minD = document.getElementById("DiaMin");
    // Divs de la hora
    const maxH = document.getElementById("HoraMax");
    const minH = document.getElementById("HoraMin");
    // Mostramos el valor
    maxV.textContent = `${max.valor} ${config.unidad}`
    minV.textContent = `${min.valor} ${config.unidad}`
    //Mostramos la velocidad
    maxVel.textContent = `${max.vel} km/h`
    minVel.textContent = `${min.vel} km/h`
    // Mostramos el dia
    maxD.textContent = `${max.dia}`
    minD.textContent = `${min.dia}`
    // Mostramos la hora
    maxH.textContent = `${max.hora}`
    minH.textContent = `${min.hora}`
}
import { eventosMapa } from './eventosMapa.js'
import { eventosUI } from './eventosUI.js'
//Token de la api de mapbox
mapboxgl.accessToken = 'pk.eyJ1Ijoia2lkYXJpcGciLCJhIjoiY21iZXc0c2p2MHVtMjJrcW4zbnl6Mm1zMCJ9.5dSiaF_g0QgLM9fD9DB1yw';
export const config = {
    apiUrl: "http://localhost:7211",
    //Constante de la tabla
    tabla: "p25",
    // Limites para la leyenda
    limites: [10, 20, 25, 50, 75],
    // Unidad de la tabla actual
    unidad: "ug/m^3",
    // Ultimo GeoJSON dibujado en el mapa
    geoJSONOG: null,
    // GeoJSON para filtros sin perder el original
    geoJSONFiltrado: null,
    // Numero de filtros consecutivos
    numFiltros: 0,
    // Array para guardar las bounding boxes de un segmento
    listaBBox: [],
    // Array para guardar los nombres que se muestren en visDrop
    listaNombres: [],
    // Marcador
    poi: null,
    // Bool que indica si se esta en modo Crear o no
    boolCrear: false
}
//Iniciamos el mapa centrado en la ZBE de Valladolid
export const map = new mapboxgl.Map({
    container: 'map',
    style: 'mapbox://styles/mapbox/light-v11',
    center: [-4.725022, 41.652911],
    zoom: 15.5,
    basemap: {
        lightPreset: 'day',
        showPointOfInterestLabels: false,
    }
});
eventosMapa()
document.addEventListener("DOMContentLoaded", function () {
    eventosUI()  
})

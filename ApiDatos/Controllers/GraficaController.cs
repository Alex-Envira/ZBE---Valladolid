using MathNet.Numerics;
using MathNet.Numerics.Distributions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Npgsql;
using ScottPlot;
using ScottPlot.Plottables;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace ApiDatos.Controllers
{
    [Route("api/[controller]/{tabla}")]
    [ApiController]
    public class GraficaController : ControllerBase
    {
        private readonly string connection;

        public GraficaController(IConfiguration configuration)
        {
            connection = configuration.GetConnectionString("DefaultConnection");
        }
        private static readonly HashSet<string> TablasValidas = new()
        {
            "nivson", "p25", "p10", "no2"
        };
        //Validador de las tablas
        private bool EsTablaValida(string tabla)
        {
            return TablasValidas.Contains(tabla.ToLower());
        }
        [HttpGet]
        public async Task<IActionResult> Get(string tabla, [FromQuery] DateTime inicio, [FromQuery] DateTime fin)
        {
            //Validamos la tabla
            if (!EsTablaValida(tabla)) { return BadRequest("Tabla no válida"); }
            //Objeto para dibujar
            ScottPlot.Plot plot = new ScottPlot.Plot();
            // Lista con el index de la ruta
            List<int> listaRutas = new List<int>();
            // Diccionario rutas-indice lista
            Dictionary<int,int> DicRutaIndice = new Dictionary<int,int>();
            // Listas para guardar los puntos
            List<List<Double>> ListasCont = new List<List<Double>>();
            List<List<Double>> ListasValores = new List<List<Double>>();
            List<String> ListaDias = new List<string>();
            int cont = 1;
            // Colores para lás lineas
            Color[] coloresLinea = { Colors.Blue, Colors.Red };
            int posCol = 0;
            // Ticks para las fechas
            // create a manual tick generator and add ticks
            ScottPlot.TickGenerators.NumericManual ticks = new();
            // Abrimos la conexión con la BD
            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();

            // Consulta a ejecutar
            var sql = $@"SELECT value, route, time
                FROM {tabla}
                WHERE time >= @inicio AND time < @fin AND flag = 1
                ORDER BY route, time";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("inicio", inicio.Date);
            cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                // Leemos los valores de la linea
                double valor = reader.GetDouble(0);
                int route = reader.GetInt32(1);
                DateTime fecha = reader.GetDateTime(2);
                string Dia = fecha.ToString("dd/MM/yyyy \n HH:mm");
                // Si no hemos visto esa ruta todavia
                if (!listaRutas.Contains(route))
                {
                    //Añadimos la ruta a la lista
                    listaRutas.Add(route);
                    //Enlazamos la ruta al indice
                    DicRutaIndice.Add(route,ListasValores.Count);
                    //Añadimos la lista con el valor, la posicion y el dia leido
                    ListasValores.Add(new List<double> {valor});
                    ListasCont.Add(new List<double> { cont });
                    ListaDias.Add(Dia);
                }
                else // Si hemos visto la ruta antes
                {
                    // Buscamos el indice enlazado a la ruta
                    int index = DicRutaIndice[route];
                    // Metemos en la lista adecuada la posición y el valor
                    ListasValores[index].Add(valor);
                    ListasCont[index].Add(cont);
                }
                // Pasamos a la siguiente posición
                cont++;
            }
            // Recorremos la lista de rutas
            foreach (var ruta in listaRutas) {
                // Sacamos posición de las listas
                int index = DicRutaIndice[ruta];
                // Sacamos los arrays de la linea correspondientes
                Double[] ejeX = ListasCont[index].ToArray();
                Double[] ejeY = ListasValores[index].ToArray();
                // Añadir los puntos
                plot.Add.ScatterLine(ejeX, ejeY, coloresLinea[posCol]);
                // Ponemos el día de cada ruta en la primera posición de la misma
                ticks.AddMajor(ejeX[0], ListaDias[index]);
                // Hay 2 colores, si es 0 pintamos azul, si es 1 pintamos rojo. Se van intercalando
                if (posCol == 0) {posCol = 1;}
                else {posCol = 0;}
            }
            // Ponemos las fechas en el eje X
            plot.Axes.Bottom.TickGenerator = ticks; 
            plot.Axes.Bottom.TickLabelStyle.FontSize = 9;
            // Decorar la gráfica
            plot.Title("Tendencia valores");
            plot.YLabel("Valor medido");
            //Conseguir array de bytes de la imagen
            byte[] imageBytes = plot.GetImageBytes(400, 250, ScottPlot.ImageFormat.Png);
            // Convertir a base64
            string base64Image = Convert.ToBase64String(imageBytes);
            // Retornar JSON con la imagen
            return new JsonResult(new
            {
                success = true,
                imageBase64 = "data:image/png;base64," + base64Image
            });
        }
        
        [HttpGet("Stack")]
        public async Task<IActionResult> GetStack(string tabla, [FromQuery] DateTime inicio, [FromQuery] DateTime fin)
        {
            //Objeto para dibujar
            ScottPlot.Plot plot = new ScottPlot.Plot();
            //Validamos la tabla
            if (!EsTablaValida(tabla)) { return BadRequest("Tabla no válida"); }
            // Indice para el calculo
            var index = 0;
            // Listas para el calculo
            var listaP25 = new List<double>();
            var listaP10 = new List<double>();
            var listaNO2 = new List<double>();
            // Lista para el día
            var listaDia = new List<string>();
            // Lista para la ruta
            var listaRuta = new List<int>();
            // Lista para los ticks
            var listaTicks = new List<Tick>();
            //Categoria y colores para las barras
            string[] categoryNames = { "P2.5", "P10", "NO2" };
            Color[] categoryColors = { Colors.C0, Colors.C1, Colors.C2 };
            // Abrimos la conexión con la BD
            using var conn = new NpgsqlConnection(connection);
            await conn.OpenAsync();
            // Consultas a ejecutar
            // Tabla p25
            var sql_P25 = $@"SELECT value,time,route
                FROM P25
                WHERE time >= @inicio AND time < @fin AND flag = 1
                ORDER BY time";
            // Tabla p10
            var sql_P10 = $@"SELECT value,route
                FROM P10
                WHERE time >= @inicio AND time < @fin AND flag = 1
                ORDER BY time";
            // Tabla no2
            var sql_NO2 = $@"SELECT value,route
                FROM NO2
                WHERE time >= @inicio AND time < @fin AND flag = 1
                ORDER BY time";
            //Conteo de la muestra P25
            using (var cmd = new NpgsqlCommand(sql_P25, conn))
            {
                cmd.Parameters.AddWithValue("inicio", inicio.Date);
                cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    // Leemos los valores de la linea
                    double valor = reader.GetDouble(0);
                    DateTime dia = reader.GetDateTime(1);
                    string fecha = dia.ToString("dd/MM");
                    int route = reader.GetInt32(2);
                    // Si la ruta ya fue vista
                    if (listaRuta.Contains(route))
                    {
                        // Obtenemos el dia en el que esta guardado ese día
                        index = listaRuta.IndexOf(route);
                        // Sumamos el valor leido al valor guardado
                        listaP25[index] = valor + listaP25[index];
                    }
                    else // Si es la primera vez que leemos la ruta
                    {
                        listaRuta.Add(route);
                        // Añadimos a las listas el valor y el dia
                        listaDia.Add(fecha);
                        listaP25.Add(valor);
                    }
                }
            }
            //Conteo de la muestra P10
            using (var cmd = new NpgsqlCommand(sql_P10, conn))
            {
                cmd.Parameters.AddWithValue("inicio", inicio.Date);
                cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    //Leemos los valores de la linea
                    double valor = reader.GetDouble(0);
                    int route = reader.GetInt32(1);
                    // Se comprueba si el día se leyo en p25
                    if (listaRuta.Contains(route))
                    {
                        // Obtenemos el indice del día
                        index = listaRuta.IndexOf(route);
                        // Si el indice es menor a la longitud de la lista
                        if (index < listaP10.Count)
                        {
                            // Añadimos el valor leido al acumulado de ese dia
                            listaP10[index] = valor + listaP10[index];
                        }
                        else // Si el indice sobrepasa la longitud de la lista
                        {
                            // Tenemos que añadir valores para los días de diferencia donde no hay valores
                            // EJ index = 4, count = 2 Hay 3 días de diferencia entre el leido y el último añadido a la lista
                            // Tenemos que meter 2 dias con 0 de valor y el último con el valor que realmente queremos
                            for (int i = 0; i < index - listaP10.Count; i++) 
                            {
                                // Metemos un 0 en la posición de los días de diferencia
                                listaP10.Add(0);
                            }
                            // Añadimos el valor leido en la posición del día leido
                            listaP10.Add(valor);
                        }
                    }
                    // No hay logica si el dia no esta en la lista, porque eso quiere decir que en ese día no hubo valores de p25 leidos
                }
            }
            //Conteo de la muestra NO2
            using (var cmd = new NpgsqlCommand(sql_NO2, conn))
            {
                cmd.Parameters.AddWithValue("inicio", inicio.Date);
                cmd.Parameters.AddWithValue("fin", fin.Date.AddDays(1));

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    // Leemos los valores de la linea
                    double valor = reader.GetDouble(0);
                    int route = reader.GetInt32(1);
                    // Misma logica que en la consulta de la tabla P10
                    // pero para la tabla no2
                    if (listaRuta.Contains(route))
                    {
                        index = listaRuta.IndexOf(route);
                        if (index < listaNO2.Count)
                        {
                            listaNO2[index] = valor + listaNO2[index];
                        }
                        else
                        {
                            for (int i = 0; i < index - listaNO2.Count; i++)
                            {
                                listaNO2.Add(0);
                            }
                            listaNO2.Add(valor);
                        }
                    }
                }
            }
            // Creamos una lista para guardar todas las barras
            List<ScottPlot.Bar> bars = [];
            // Crear barra por cada día
            // Bucle for de la longitud de la lista de días
            // Hacemos 3 barras para cada día
            for (int i = 0;i<listaDia.Count;i++)
            {
                // Al hacer 3 barras de cada día
                // Necesitamos 3 posiciones distintas para que no se solapen
                // De modo que la primera posición de cada dia este cada 3 (0,3,6,9...)
                int pos = i * 3;
                // Barra de p25
                ScottPlot.Bar bar_p25 = new()
                {
                    Value = listaP25[i],
                    FillColor = categoryColors[0],
                    // Siempre la tercera posición del día
                    Position = pos+2,
                    Label = $"{listaP25[i]}",
                    CenterLabel = true,
                };
                // La añadimos a la lista
                bars.Add(bar_p25);
                // Barra de p10
                ScottPlot.Bar bar_P10 = new()
                {
                    Value = listaP10[i],
                    FillColor = categoryColors[1],
                    // Siempre en la segunda posición del dia
                    Position = pos+1,
                    Label = $"{listaP10[i]}",
                    CenterLabel=true,
                };
                // La añadimos a la lista
                bars.Add(bar_P10);
                // Barra de no2
                ScottPlot.Bar bar_NO2 = new()
                {
                    Value = listaNO2[i],
                    FillColor = categoryColors[2],
                    // Siempre la primera posicion del dia
                    Position = pos,
                    Label = $"{listaNO2[i]}",
                    CenterLabel=true,
                };
                // La añadimos a la lista
                bars.Add(bar_NO2);
            }
            // Dibujamos las barras
            var barPlot = plot.Add.Bars(bars);
            barPlot.Horizontal = true;
            // Creamos los ticks
            int posTick = 1; // El primer tick siempre esta en la segunda barra del primer dia
            int posDia = 0;
            int rutaDia = 0;
            string label;
            while (posTick < bars.Count)
            {
                if (listaDia.Count > 1)
                {
                    if (posDia == 0)
                    {
                        if (listaDia[posDia] == listaDia[posDia + 1])
                        {
                            rutaDia++;
                            label = "\n" + listaDia[posDia] + "\n - " + rutaDia;
                        }
                        else
                        {
                            label = listaDia[posDia];
                        }
                    }
                    else if (posDia == listaDia.Count - 1)
                    {
                        if (listaDia[posDia] == listaDia[posDia - 1])
                        {
                            rutaDia++;
                            label = "\n" + listaDia[posDia] + "\n - " + rutaDia;
                        }
                        else
                        {
                            label = listaDia[posDia];
                        }
                    }
                    else if (listaDia[posDia] == listaDia[posDia - 1] || listaDia[posDia] == listaDia[posDia + 1])
                    {
                        rutaDia++;
                        label = "\n" + listaDia[posDia] + "\n - " + rutaDia;
                    }
                    else
                    {
                        rutaDia = 0;
                        label = listaDia[posDia];
                    }
                }
                else
                {
                    label = listaDia[posDia];
                }
                // Añadimos el tick con su posición y el dia correspondiente
                listaTicks.Add(new Tick(posTick, label));
                // Los tick estan separados con 2 barras entre ellos (1,4,7,10...)
                posTick += 3;
                // Pasamos al siguiente día
                posDia++;
            }
            //Hacemos el array de Ticks y los añadimos al eje Y con la etiqueta girada 90º
            var ticks = listaTicks.ToArray();
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericManual(ticks);
            plot.Axes.Left.TickLabelStyle.Rotation = 90;
            // Decorar la gráfica
            plot.Title("Acumulado valores");
            plot.XLabel("Acumulado (ug/m^3)");
            //Leyenda
            for (int i = 0; i < 3; i++)
            {
                LegendItem item = new()
                {
                    LabelText = categoryNames[i],
                    FillColor = categoryColors[i]
                };
                plot.Legend.ManualItems.Add(item);
            }
            plot.Legend.Orientation = Orientation.Horizontal;
            plot.ShowLegend(Alignment.UpperRight);

            //Conseguir array de bytes de la imagen
            byte[] imageBytes = plot.GetImageBytes(400, 250, ScottPlot.ImageFormat.Png);
            // Convertir a base64
            string base64Image = Convert.ToBase64String(imageBytes);
            // Retornar JSON con la imagen
            return new JsonResult(new
            {
                success = true,
                imageBase64 = "data:image/png;base64," + base64Image
            });
        }
    }
}

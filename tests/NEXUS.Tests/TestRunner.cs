using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Nexus.Tests
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute
    {
    }

    /// <summary>La prueba necesita SQL Server: se omite sin NEXUS_TEST_SQL.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class RequiresSqlAttribute : Attribute
    {
    }

    public static class Assert
    {
        public static void True(bool condicion, string mensaje)
        {
            if (!condicion) throw new InvalidOperationException(mensaje);
        }

        public static void Equal<T>(T esperado, T obtenido, string mensaje)
        {
            if (!EqualityComparer<T>.Default.Equals(esperado, obtenido))
                throw new InvalidOperationException($"{mensaje}: se esperaba <{esperado}> y se obtuvo <{obtenido}>.");
        }
    }

    /// <summary>Carpeta temporal que se borra al terminar la prueba.</summary>
    public sealed class TempFolder : IDisposable
    {
        public TempFolder()
        {
            Ruta = Path.Combine(Path.GetTempPath(), "nexus-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Ruta);
        }

        public string Ruta { get; }

        public void Dispose() => Directory.Delete(Ruta, true);
    }

    public static class Program
    {
        public static string CadenaSql => Environment.GetEnvironmentVariable("NEXUS_TEST_SQL");

        public static async Task<int> Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string filtro = args.FirstOrDefault();
            int correctas = 0, fallidas = 0, omitidas = 0;
            Stopwatch total = Stopwatch.StartNew();

            var clases = Assembly.GetExecutingAssembly().GetTypes()
                .Where(t => t.GetMethods().Any(m => m.GetCustomAttribute<TestAttribute>() != null))
                .OrderBy(t => t.Name);

            foreach (Type clase in clases)
            {
                var metodos = clase.GetMethods()
                    .Where(m => m.GetCustomAttribute<TestAttribute>() != null)
                    .Where(m => filtro == null || $"{clase.Name}.{m.Name}".Contains(filtro, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(m => m.MetadataToken)
                    .ToList();
                if (metodos.Count == 0) continue;

                Console.WriteLine(clase.Name);
                bool sinSql = clase.GetCustomAttribute<RequiresSqlAttribute>() != null && string.IsNullOrWhiteSpace(CadenaSql);

                foreach (MethodInfo metodo in metodos)
                {
                    if (sinSql)
                    {
                        omitidas++;
                        Console.WriteLine($"  - OMITIDA  {metodo.Name}");
                        continue;
                    }

                    try
                    {
                        object instancia = metodo.IsStatic ? null : Activator.CreateInstance(clase);
                        if (metodo.Invoke(instancia, null) is Task tarea)
                            await tarea.WaitAsync(TimeSpan.FromSeconds(90));
                        correctas++;
                        Console.WriteLine($"  ✔ {metodo.Name}");
                    }
                    catch (Exception ex)
                    {
                        Exception causa = ex is TargetInvocationException ? ex.InnerException : ex;
                        fallidas++;
                        Console.WriteLine($"  ✖ {metodo.Name}: {causa.Message}");
                    }
                }
            }

            Console.WriteLine();
            Console.WriteLine($"Correctas: {correctas}  Fallidas: {fallidas}  Omitidas: {omitidas}  ({total.Elapsed.TotalSeconds:F1} s)");
            if (omitidas > 0)
                Console.WriteLine("Para las pruebas de SQL Server define NEXUS_TEST_SQL con la cadena de una base de pruebas.");
            return fallidas == 0 && correctas > 0 ? 0 : 1;
        }
    }
}

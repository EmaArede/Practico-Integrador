using Datos;

namespace Practico.Starter;

class Program
{
    static void Main(string[] args)
    {
        Motor motor = SeleccionarMotor(args);
        Console.WriteLine($"\n=====  MOTOR: {motor}  =====\n");

        var acceso = FabricaDeMotor.Crear(motor);

        try
        {
            Console.WriteLine("RF2 – Crear estructura");
            acceso.CrearEstructura();
            Console.WriteLine();

            Console.WriteLine("RF3 – Insertar datos de prueba");
            acceso.InsertarDatosPrueba();
            Console.WriteLine();

            Console.WriteLine("RF4 – Ejecutar operaciones (C1, C2, U1, D1)");
            acceso.EjecutarOperaciones();
            Console.WriteLine();

            Console.WriteLine("RF5 – Demostrar rollback");
            acceso.DemostrarRollback();
            Console.WriteLine();

            Console.WriteLine($"===== FIN ({motor}) =====\n");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }

    static Motor SeleccionarMotor(string[] args)
    {
        if (args.Length > 0)
        {
            return args[0].ToLower() switch
            {
                "postgres" => Motor.Postgres,
                "sqlserver" => Motor.SqlServer,
                "mysql" => Motor.MySql,
                _ => throw new ArgumentException($"Motor desconocido: {args[0]}")
            };
        }

        Console.WriteLine("Seleccione el motor:");
        Console.WriteLine("1 - PostgreSQL");
        Console.WriteLine("2 - SQL Server");
        Console.WriteLine("3 - MySQL");
        Console.Write("Opción: ");

        var input = Console.ReadLine();
        return input switch
        {
            "1" => Motor.Postgres,
            "2" => Motor.SqlServer,
            "3" => Motor.MySql,
            _ => throw new ArgumentException("Opción inválida")
        };
    }
}
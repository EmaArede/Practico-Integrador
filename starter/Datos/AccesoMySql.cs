using System;
using System.Data;
using MySqlConnector;
using Dominio;

namespace Datos;

public class AccesoMySql : IAccesoDatos
{
    private const string DefaultServer = "localhost";
    private const string DefaultPort = "3306";
    private const string DefaultUser = "root";
    private const string DefaultPassword = "Curso.NET2026";
    private const string DefaultDatabase = "practico";

    private readonly string _serverConnectionString;
    private readonly string _databaseConnectionString;
    private readonly string _databaseName;

    public AccesoMySql()
    {
        var builder = new MySqlConnectionStringBuilder();
        string? fullConnectionString = Environment.GetEnvironmentVariable("MYSQL_CONNECTION_STRING");

        if (!string.IsNullOrWhiteSpace(fullConnectionString))
        {
            builder.ConnectionString = fullConnectionString;
        }
        else
        {
            string server = Environment.GetEnvironmentVariable("MYSQL_SERVER") ?? DefaultServer;
            string port = Environment.GetEnvironmentVariable("MYSQL_PORT") ?? DefaultPort;
            string user = Environment.GetEnvironmentVariable("MYSQL_USER") ?? DefaultUser;
            string password = Environment.GetEnvironmentVariable("MYSQL_PASSWORD") ?? DefaultPassword;

            builder.Server = server;
            builder.Port = uint.Parse(port);
            builder.UserID = user;
            builder.Password = password;
            builder.SslMode = MySqlSslMode.None;
            builder.AllowPublicKeyRetrieval = true;
        }

        _databaseName = Environment.GetEnvironmentVariable("MYSQL_DATABASE") ?? builder.Database ?? DefaultDatabase;
        builder.Database = _databaseName;

        _databaseConnectionString = builder.ConnectionString;

        builder.Database = string.Empty;
        _serverConnectionString = builder.ConnectionString;
    }

    private MySqlConnection CreateServerConnection()
    {
        return new MySqlConnection(_serverConnectionString);
    }

    private MySqlConnection CreateDatabaseConnection()
    {
        return new MySqlConnection(_databaseConnectionString);
    }

    private MySqlConnection OpenServerConnection()
    {
        var conn = CreateServerConnection();
        try
        {
            conn.Open();
            return conn;
        }
        catch (MySqlException ex) when (ex.Number == 1045)
        {
            conn.Dispose();
            throw new InvalidOperationException(
                "MySQL access denied. Revisa MYSQL_SERVER, MYSQL_USER, MYSQL_PASSWORD y que el usuario tenga permisos desde el host actual.",
                ex);
        }
    }

    private MySqlConnection OpenDatabaseConnection()
    {
        var conn = CreateDatabaseConnection();
        try
        {
            conn.Open();
            return conn;
        }
        catch (MySqlException ex) when (ex.Number == 1045)
        {
            conn.Dispose();
            throw new InvalidOperationException(
                "MySQL access denied para la base de datos. Revisa MYSQL_SERVER, MYSQL_USER, MYSQL_PASSWORD y MYSQL_DATABASE.",
                ex);
        }
    }

    public void CrearEstructura()
    {
        using var conn = OpenServerConnection();

        string createDb = $"CREATE DATABASE IF NOT EXISTS `{_databaseName}`";
        using (var cmd = new MySqlCommand(createDb, conn))
        {
            cmd.ExecuteNonQuery();
            Console.WriteLine($"Base '{_databaseName}' creada (o ya existía).");
        }

        conn.ChangeDatabase(_databaseName);

        string ddl = @"
            DROP TABLE IF EXISTS detalle_pedido;
            DROP TABLE IF EXISTS pedidos;
            DROP TABLE IF EXISTS productos;
            DROP TABLE IF EXISTS categorias;
            DROP TABLE IF EXISTS clientes;

            CREATE TABLE categorias (
                id INT AUTO_INCREMENT PRIMARY KEY,
                nombre VARCHAR(100) NOT NULL
            );

            CREATE TABLE productos (
                id INT AUTO_INCREMENT PRIMARY KEY,
                nombre VARCHAR(100) NOT NULL,
                precio DECIMAL(12,2) NOT NULL,
                categoria_id INT,
                FOREIGN KEY (categoria_id) REFERENCES categorias(id)
            );

            CREATE TABLE clientes (
                id INT AUTO_INCREMENT PRIMARY KEY,
                nombre VARCHAR(100) NOT NULL,
                email VARCHAR(100) NOT NULL
            );

            CREATE TABLE pedidos (
                id INT AUTO_INCREMENT PRIMARY KEY,
                cliente_id INT,
                fecha DATE NOT NULL,
                FOREIGN KEY (cliente_id) REFERENCES clientes(id)
            );

            CREATE TABLE detalle_pedido (
                pedido_id INT,
                producto_id INT,
                cantidad INT NOT NULL,
                precio_unitario DECIMAL(12,2) NOT NULL,
                PRIMARY KEY (pedido_id, producto_id),
                FOREIGN KEY (pedido_id) REFERENCES pedidos(id),
                FOREIGN KEY (producto_id) REFERENCES productos(id)
            );
        ";

        using var cmdDdl = new MySqlCommand(ddl, conn);
        cmdDdl.ExecuteNonQuery();
        Console.WriteLine("Estructura (5 tablas) creada.");
    }

    public void InsertarDatosPrueba()
    {
        using var conn = OpenDatabaseConnection();
        using var tx = conn.BeginTransaction();

        try
        {
            int catElectronica = InsertarCategoria(conn, tx, "Electrónica");
            int catLibros = InsertarCategoria(conn, tx, "Libros");
            int catHogar = InsertarCategoria(conn, tx, "Hogar");

            int prod1 = InsertarProducto(conn, tx, "Notebook 14\"", 850000m, catElectronica);
            int prod2 = InsertarProducto(conn, tx, "Mouse inalámbrico", 12000m, catElectronica);
            int prod3 = InsertarProducto(conn, tx, "Teclado mecánico", 35000m, catElectronica);
            int prod4 = InsertarProducto(conn, tx, "Clean Code", 28000m, catLibros);
            int prod5 = InsertarProducto(conn, tx, "Lámpara LED escritorio", 15000m, catHogar);

            int cli1 = InsertarCliente(conn, tx, "Juan Pérez", "juan@mail.com");
            int cli2 = InsertarCliente(conn, tx, "María Gómez", "maria@mail.com");

            int ped1 = InsertarPedido(conn, tx, cli1, DateTime.Now);
            int ped2 = InsertarPedido(conn, tx, cli2, DateTime.Now);

            InsertarDetalle(conn, tx, ped1, prod2, 2, 12000m);
            InsertarDetalle(conn, tx, ped1, prod1, 1, 850000m);
            InsertarDetalle(conn, tx, ped1, prod3, 1, 35000m);

            InsertarDetalle(conn, tx, ped2, prod4, 1, 28000m);
            InsertarDetalle(conn, tx, ped2, prod5, 3, 15000m);

            tx.Commit();
            Console.WriteLine("Datos de prueba insertados (commit).");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private int InsertarCategoria(MySqlConnection conn, MySqlTransaction tx, string nombre)
    {
        using var cmd = new MySqlCommand("INSERT INTO categorias (nombre) VALUES (@nombre); SELECT LAST_INSERT_ID();", conn, tx);
        cmd.Parameters.AddWithValue("@nombre", nombre);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private int InsertarProducto(MySqlConnection conn, MySqlTransaction tx, string nombre, decimal precio, int categoriaId)
    {
        using var cmd = new MySqlCommand("INSERT INTO productos (nombre, precio, categoria_id) VALUES (@nombre, @precio, @categoria_id); SELECT LAST_INSERT_ID();", conn, tx);
        cmd.Parameters.AddWithValue("@nombre", nombre);
        cmd.Parameters.AddWithValue("@precio", precio);
        cmd.Parameters.AddWithValue("@categoria_id", categoriaId);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private int InsertarCliente(MySqlConnection conn, MySqlTransaction tx, string nombre, string email)
    {
        using var cmd = new MySqlCommand("INSERT INTO clientes (nombre, email) VALUES (@nombre, @email); SELECT LAST_INSERT_ID();", conn, tx);
        cmd.Parameters.AddWithValue("@nombre", nombre);
        cmd.Parameters.AddWithValue("@email", email);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private int InsertarPedido(MySqlConnection conn, MySqlTransaction tx, int clienteId, DateTime fecha)
    {
        using var cmd = new MySqlCommand("INSERT INTO pedidos (cliente_id, fecha) VALUES (@cliente_id, @fecha); SELECT LAST_INSERT_ID();", conn, tx);
        cmd.Parameters.AddWithValue("@cliente_id", clienteId);
        cmd.Parameters.AddWithValue("@fecha", fecha);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private void InsertarDetalle(MySqlConnection conn, MySqlTransaction tx, int pedidoId, int productoId, int cantidad, decimal precioUnitario)
    {
        using var cmd = new MySqlCommand("INSERT INTO detalle_pedido (pedido_id, producto_id, cantidad, precio_unitario) VALUES (@pedido_id, @producto_id, @cantidad, @precio_unitario)", conn, tx);
        cmd.Parameters.AddWithValue("@pedido_id", pedidoId);
        cmd.Parameters.AddWithValue("@producto_id", productoId);
        cmd.Parameters.AddWithValue("@cantidad", cantidad);
        cmd.Parameters.AddWithValue("@precio_unitario", precioUnitario);
        cmd.ExecuteNonQuery();
    }

    public void EjecutarOperaciones()
    {
        using var conn = OpenDatabaseConnection();
        using var tx = conn.BeginTransaction();

        try
        {
            Console.WriteLine("[C1] Productos con su categoría:");
            using (var cmd = new MySqlCommand(@"
                SELECT p.id, p.nombre, p.precio, c.nombre AS categoria
                FROM productos p
                INNER JOIN categorias c ON p.categoria_id = c.id
                ORDER BY p.id", conn, tx))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    Console.WriteLine($"  #{reader["id"]} {reader["nombre"]} – ${reader["precio"]:F2} [{reader["categoria"]}]");
                }
            }

            Console.WriteLine("[C2] Detalle y total del pedido #1:");
            using (var cmd = new MySqlCommand(@"
                SELECT p.nombre, d.cantidad, d.precio_unitario, (d.cantidad * d.precio_unitario) AS subtotal
                FROM detalle_pedido d
                INNER JOIN productos p ON d.producto_id = p.id
                WHERE d.pedido_id = 1", conn, tx))
            using (var reader = cmd.ExecuteReader())
            {
                decimal total = 0;
                while (reader.Read())
                {
                    decimal subtotal = reader.GetDecimal(3);
                    total += subtotal;
                    Console.WriteLine($"  {reader["nombre"]} x{reader["cantidad"]} @ ${reader["precio_unitario"]:F2} = ${subtotal:F2}");
                }
                Console.WriteLine($"  TOTAL pedido #1: ${total:F2}");
            }

            using (var cmd = new MySqlCommand("UPDATE productos SET precio = precio * 1.10 WHERE categoria_id = @cat_id", conn, tx))
            {
                cmd.Parameters.AddWithValue("@cat_id", 1);
                int rows = cmd.ExecuteNonQuery();
                Console.WriteLine($"[U1] Subí 10% precios de categoría #1 –> {rows} filas.");
            }

            using (var cmd = new MySqlCommand("DELETE FROM detalle_pedido WHERE pedido_id = 1 AND producto_id = 2", conn, tx))
            {
                int rows = cmd.ExecuteNonQuery();
                Console.WriteLine($"[D1] Borré línea (pedido 1, producto 2) –> {rows} filas.");
            }

            tx.Commit();
            Console.WriteLine("Operaciones confirmadas (commit).");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void DemostrarRollback()
    {
        using var conn = OpenDatabaseConnection();

        decimal precioAntes;
        using (var cmd = new MySqlCommand("SELECT precio FROM productos WHERE id = 1", conn))
        {
            precioAntes = Convert.ToDecimal(cmd.ExecuteScalar());
        }
        Console.WriteLine($"Precio del producto #1 ANTES: ${precioAntes:F2}");

        using var tx = conn.BeginTransaction();
        try
        {
            using var cmd = new MySqlCommand("UPDATE productos SET precio = 1 WHERE id = 1", conn, tx);
            cmd.ExecuteNonQuery();
            Console.WriteLine("UPDATE aplicado (precio -> 1) dentro de la transacción.");
            throw new Exception("Error simulado: algo salió mal.");
        }
        catch (Exception ex)
        {
            tx.Rollback();
            Console.WriteLine($"Excepción capturada -> ROLLBACK. ({ex.Message})");
        }

        using (var cmd = new MySqlCommand("SELECT precio FROM productos WHERE id = 1", conn))
        {
            decimal precioDespues = Convert.ToDecimal(cmd.ExecuteScalar());
            Console.WriteLine($"Precio del producto #1 DESPUÉS: ${precioDespues:F2}");
            if (precioDespues == precioAntes)
                Console.WriteLine("OK: el rollback funcionó, el dato NO cambió.");
            else
                Console.WriteLine("ERROR: el dato cambió, rollback no funcionó.");
        }
    }
}
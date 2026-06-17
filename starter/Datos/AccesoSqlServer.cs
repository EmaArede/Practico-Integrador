using System;
using System.Data;
using Microsoft.Data.SqlClient;
using Dominio;

namespace Datos;

public class AccesoSqlServer : IAccesoDatos
{
    private readonly string _connectionString;

    public AccesoSqlServer()
    {
        string server = Environment.GetEnvironmentVariable("SQLSERVER_SERVER") ?? "localhost,1433";
        string user = Environment.GetEnvironmentVariable("SQLSERVER_USER") ?? "sa";
        string password = Environment.GetEnvironmentVariable("SQLSERVER_PASSWORD") ?? "Curso.NET2026";

        _connectionString = $"Server={server};User Id={user};Password={password};Encrypt=False;TrustServerCertificate=True;";
    }

    public void CrearEstructura()
    {
        using var conn = new SqlConnection(_connectionString + "Initial Catalog=master");
        conn.Open();

        string createDb = @"
            IF DB_ID('practico') IS NULL
                CREATE DATABASE practico";
        using (var cmd = new SqlCommand(createDb, conn))
        {
            cmd.ExecuteNonQuery();
            Console.WriteLine("Base 'practico' creada (o ya existía).");
        }

        conn.ChangeDatabase("practico");

        string ddl = @"
            IF OBJECT_ID('detalle_pedido', 'U') IS NOT NULL DROP TABLE detalle_pedido;
            IF OBJECT_ID('pedidos', 'U') IS NOT NULL DROP TABLE pedidos;
            IF OBJECT_ID('productos', 'U') IS NOT NULL DROP TABLE productos;
            IF OBJECT_ID('categorias', 'U') IS NOT NULL DROP TABLE categorias;
            IF OBJECT_ID('clientes', 'U') IS NOT NULL DROP TABLE clientes;

            CREATE TABLE categorias (
                id INT IDENTITY(1,1) PRIMARY KEY,
                nombre VARCHAR(100) NOT NULL
            );

            CREATE TABLE productos (
                id INT IDENTITY(1,1) PRIMARY KEY,
                nombre VARCHAR(100) NOT NULL,
                precio DECIMAL(12,2) NOT NULL,
                categoria_id INT REFERENCES categorias(id)
            );

            CREATE TABLE clientes (
                id INT IDENTITY(1,1) PRIMARY KEY,
                nombre VARCHAR(100) NOT NULL,
                email VARCHAR(100) NOT NULL
            );

            CREATE TABLE pedidos (
                id INT IDENTITY(1,1) PRIMARY KEY,
                cliente_id INT REFERENCES clientes(id),
                fecha DATE NOT NULL
            );

            CREATE TABLE detalle_pedido (
                pedido_id INT REFERENCES pedidos(id),
                producto_id INT REFERENCES productos(id),
                cantidad INT NOT NULL,
                precio_unitario DECIMAL(12,2) NOT NULL,
                PRIMARY KEY (pedido_id, producto_id)
            );
        ";

        using var cmdDdl = new SqlCommand(ddl, conn);
        cmdDdl.ExecuteNonQuery();
        Console.WriteLine("Estructura (5 tablas) creada.");
    }

    public void InsertarDatosPrueba()
    {
        using var conn = new SqlConnection(_connectionString + "Initial Catalog=practico");
        conn.Open();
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

    private int InsertarCategoria(SqlConnection conn, SqlTransaction tx, string nombre)
    {
        using var cmd = new SqlCommand("INSERT INTO categorias (nombre) VALUES (@nombre); SELECT SCOPE_IDENTITY();", conn, tx);
        cmd.Parameters.AddWithValue("@nombre", nombre);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private int InsertarProducto(SqlConnection conn, SqlTransaction tx, string nombre, decimal precio, int categoriaId)
    {
        using var cmd = new SqlCommand("INSERT INTO productos (nombre, precio, categoria_id) VALUES (@nombre, @precio, @categoria_id); SELECT SCOPE_IDENTITY();", conn, tx);
        cmd.Parameters.AddWithValue("@nombre", nombre);
        cmd.Parameters.AddWithValue("@precio", precio);
        cmd.Parameters.AddWithValue("@categoria_id", categoriaId);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private int InsertarCliente(SqlConnection conn, SqlTransaction tx, string nombre, string email)
    {
        using var cmd = new SqlCommand("INSERT INTO clientes (nombre, email) VALUES (@nombre, @email); SELECT SCOPE_IDENTITY();", conn, tx);
        cmd.Parameters.AddWithValue("@nombre", nombre);
        cmd.Parameters.AddWithValue("@email", email);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private int InsertarPedido(SqlConnection conn, SqlTransaction tx, int clienteId, DateTime fecha)
    {
        using var cmd = new SqlCommand("INSERT INTO pedidos (cliente_id, fecha) VALUES (@cliente_id, @fecha); SELECT SCOPE_IDENTITY();", conn, tx);
        cmd.Parameters.AddWithValue("@cliente_id", clienteId);
        cmd.Parameters.AddWithValue("@fecha", fecha);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private void InsertarDetalle(SqlConnection conn, SqlTransaction tx, int pedidoId, int productoId, int cantidad, decimal precioUnitario)
    {
        using var cmd = new SqlCommand("INSERT INTO detalle_pedido (pedido_id, producto_id, cantidad, precio_unitario) VALUES (@pedido_id, @producto_id, @cantidad, @precio_unitario)", conn, tx);
        cmd.Parameters.AddWithValue("@pedido_id", pedidoId);
        cmd.Parameters.AddWithValue("@producto_id", productoId);
        cmd.Parameters.AddWithValue("@cantidad", cantidad);
        cmd.Parameters.AddWithValue("@precio_unitario", precioUnitario);
        cmd.ExecuteNonQuery();
    }

    public void EjecutarOperaciones()
    {
        using var conn = new SqlConnection(_connectionString + "Initial Catalog=practico");
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            Console.WriteLine("[C1] Productos con su categoría:");
            using (var cmd = new SqlCommand(@"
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
            using (var cmd = new SqlCommand(@"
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

            using (var cmd = new SqlCommand("UPDATE productos SET precio = precio * 1.10 WHERE categoria_id = @cat_id", conn, tx))
            {
                cmd.Parameters.AddWithValue("@cat_id", 1);
                int rows = cmd.ExecuteNonQuery();
                Console.WriteLine($"[U1] Subí 10% precios de categoría #1 –> {rows} filas.");
            }

            using (var cmd = new SqlCommand("DELETE FROM detalle_pedido WHERE pedido_id = 1 AND producto_id = 2", conn, tx))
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
        using var conn = new SqlConnection(_connectionString + "Initial Catalog=practico");
        conn.Open();

        decimal precioAntes;
        using (var cmd = new SqlCommand("SELECT precio FROM productos WHERE id = 1", conn))
        {
            precioAntes = Convert.ToDecimal(cmd.ExecuteScalar());
        }
        Console.WriteLine($"Precio del producto #1 ANTES: ${precioAntes:F2}");

        using var tx = conn.BeginTransaction();
        try
        {
            using var cmd = new SqlCommand("UPDATE productos SET precio = 1 WHERE id = 1", conn, tx);
            cmd.ExecuteNonQuery();
            Console.WriteLine("UPDATE aplicado (precio -> 1) dentro de la transacción.");
            throw new Exception("Error simulado: algo salió mal.");
        }
        catch (Exception ex)
        {
            tx.Rollback();
            Console.WriteLine($"Excepción capturada -> ROLLBACK. ({ex.Message})");
        }

        using (var cmd = new SqlCommand("SELECT precio FROM productos WHERE id = 1", conn))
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
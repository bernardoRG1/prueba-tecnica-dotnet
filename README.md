# PropertyManagement API

API REST para administrar edificios en renta: unidades, inquilinos, contratos, técnicos, solicitudes de mantenimiento y visitas.

- **Stack:** C# / .NET 10, ASP.NET Core (controladores), EF Core 10, SQL Server 2022.
- **Documentación de la API:** OpenAPI + Scalar.
- Las decisiones técnicas y su justificación están en [DECISIONES.md](DECISIONES.md).

## Cómo correrlo

Solo se necesita [Docker](https://docs.docker.com/get-docker/).

```bash
docker compose up --build
```

Esto levanta SQL Server, espera a que esté sano, compila la API, aplica las migraciones (esquema, índices y el procedimiento almacenado del reporte) y carga el seed.

| Qué | Dónde |
| --- | --- |
| Documentación interactiva (Scalar) | http://localhost:8080/scalar |
| Documento OpenAPI | http://localhost:8080/openapi/v1.json |
| SQL Server | `localhost,1433`, usuario `sa`, contraseña `Dev_Passw0rd_2026` |

Para empezar desde cero (borra los datos):

```bash
docker compose down -v
docker compose up --build
```

Si un puerto está ocupado o quieres otra contraseña, copia `.env.example` a `.env` y cambia `DB_PASSWORD`, `DB_PORT` o `APP_PORT`.

### Sin Docker para la API

Con el SDK de .NET 10 y SQL Server ya corriendo (por ejemplo `docker compose up db`):

```bash
cd PropertyManagement.Api
export ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=PropertyManagementDb;User Id=sa;Password=Dev_Passw0rd_2026;Encrypt=True;TrustServerCertificate=True"
dotnet run
```

La cadena de conexión no está en `appsettings.json` a propósito (tiene contraseña): se pasa por variable de entorno, igual que en `compose.yaml`. Con `dotnet run` la API también queda en http://localhost:8080.

## Datos de prueba (seed)

Se cargan al arrancar la API. El seed es idempotente: corre en una transacción y, si ya hay datos, no inserta nada. Reiniciar la API no duplica registros.

| Qué | Cantidad |
| --- | --- |
| Edificios | 3 (Torre del Pacifico, Residencial Las Palmas, Condominios Marina) |
| Unidades | 30, 10 por edificio. Las unidades `001` y `002` de cada edificio son `Local` (piso 1); el resto son `Departamento` (pisos 2 a 5). |
| Inquilinos | 20. El inquilino N tiene contrato vigente en la unidad con Id N (unidades 1 a 20). Hay además 4 contratos ya terminados. Las unidades 21 a 30 (Condominios Marina) están desocupadas. |
| Técnicos | 5: dos de Plomería, dos de Electricidad y uno General. Pedro Martinez (Id 5) está inactivo. |
| Solicitudes | 100 repartidas en los últimos 6 meses: 20 por estado, todas las prioridades y categorías. |
| Visitas | Una por cada solicitud cerrada. |

## Endpoints

### Escritura

| Método | Ruta | Reglas |
| --- | --- | --- |
| `POST` | `/api/maintenance-requests` | 1 y 2 |
| `POST` | `/api/maintenance-requests/{id}/visits` | 6 |
| `PATCH` | `/api/maintenance-requests/{id}/status` | 3, 4 y 5 |

### Consultas

| Método | Ruta | Cómo está hecha |
| --- | --- | --- |
| `GET` | `/api/properties/{id}/units` | LINQ |
| `GET` | `/api/maintenance-requests?status=&priority=&propertyId=&from=&to=&page=&pageSize=` | LINQ, paginado |
| `GET` | `/api/tenants/{id}/history` | LINQ |
| `GET` | `/api/reports/properties-summary?from=&to=` | **T-SQL a mano:** procedimiento `[dbo].[usp_PropertiesSummary]` |
| `GET` | `/api/reports/technicians-workload` | LINQ |

### Errores

Todas las respuestas de error usan el formato `ProblemDetails` (RFC 9457):

| Código | Cuándo |
| --- | --- |
| `400` | Datos de entrada inválidos. Incluye `errors` con el detalle por campo. |
| `404` | El recurso o alguna entidad referenciada no existe. |
| `409` | Se viola una regla de negocio: transición inválida, técnico inactivo, unidad sin contrato vigente, etc. |
| `500` | Error inesperado. No expone detalles internos. |

## Cómo probar los endpoints

Lo más fácil es usar Scalar en http://localhost:8080/scalar: cada endpoint tiene su formulario.

El archivo [PropertyManagement.Api.http](PropertyManagement.Api/PropertyManagement.Api.http) tiene las mismas peticiones listas para ejecutar desde VS Code (extensión REST Client) o desde Visual Studio.

Con `curl`, un recorrido completo (sustituir `{id}` por el id que devuelve el paso 1):

```bash
# 1. Crear una solicitud (unidad 1, inquilino 1 con contrato vigente) -> 201
curl -X POST http://localhost:8080/api/maintenance-requests \
  -H "Content-Type: application/json" \
  -d '{"unitId":1,"tenantId":1,"title":"Fuga en cocina","description":"Gotea la tuberia del fregadero","category":"General","priority":"Alta"}'

# 2. Asignar técnico -> 200
curl -X PATCH http://localhost:8080/api/maintenance-requests/{id}/status \
  -H "Content-Type: application/json" -d '{"status":"Asignada","technicianId":1}'

# 3. Pasar a EnProgreso -> 200
curl -X PATCH http://localhost:8080/api/maintenance-requests/{id}/status \
  -H "Content-Type: application/json" -d '{"status":"EnProgreso"}'

# 4. Registrar una visita -> 201
curl -X POST http://localhost:8080/api/maintenance-requests/{id}/visits \
  -H "Content-Type: application/json" -d '{"technicianId":1,"notes":"Se cambio el empaque","cost":350.50}'

# 5. Cerrar -> 200 (sin visitas respondería 409)
curl -X PATCH http://localhost:8080/api/maintenance-requests/{id}/status \
  -H "Content-Type: application/json" -d '{"status":"Cerrada"}'
```

Casos de error que vale la pena probar:

| Petición | Resultado |
| --- | --- |
| Crear solicitud con `unitId: 1` y `tenantId: 2` | `409`: el inquilino no tiene contrato vigente en esa unidad. |
| Crear solicitud con `unitId: 25` (desocupada) | `409`: la unidad no tiene contrato vigente. |
| Asignar con `technicianId: 5` (inactivo) | `409` |
| Pasar de `Abierta` a `Cerrada` | `409`: transición inválida. |
| Visita con `cost: -10` | `400` |
| `GET /api/properties/99/units` | `404` |

Consultas:

```bash
curl http://localhost:8080/api/properties/1/units
curl "http://localhost:8080/api/maintenance-requests?status=Cerrada&propertyId=1&page=1&pageSize=10"
curl http://localhost:8080/api/tenants/1/history
curl "http://localhost:8080/api/reports/properties-summary?from=2026-06-01&to=2026-12-31"
curl http://localhost:8080/api/reports/technicians-workload
```

En PowerShell usa `curl.exe` en lugar de `curl`, o usa Scalar.

## Pruebas automatizadas

Requieren el SDK de .NET 10 y Docker corriendo; las de integración levantan su propio SQL Server con Testcontainers, así que no usan ni tocan la base de `docker compose`.

```bash
dotnet test PropertyManagement.sln
```

| Tipo | Qué cubren |
| --- | --- |
| Unitarias (`Unit/`) | Todas las transiciones de estado permitidas y no permitidas (regla 3); validaciones de entrada: técnico obligatorio al asignar, costo obligatorio y no negativo (regla 6). |
| Integración (`Integration/`) | La API completa contra SQL Server real, con migraciones y seed: creación de solicitudes (reglas 1 y 2, 404, 400), ciclo completo hasta `Cerrada`, cerrar sin visitas, técnico inactivo, transición inválida, y las 5 consultas, incluido el procedimiento almacenado. |

GitHub Actions ([.github/workflows/ci.yml](.github/workflows/ci.yml)) compila la solución, corre todas las pruebas y construye la imagen de Docker de la API en cada push a `main` y en cada pull request.

## Supuestos

Donde el enunciado no lo define, tomé estos supuestos:

- **Fechas:** se guardan y se devuelven en UTC; el JSON lleva la `Z`. Un contrato está vigente si `StartDate <= hoy` y (`EndDate` es nulo o `EndDate >= hoy`), comparando contra la fecha UTC.
- **Rangos de fechas** (`from`/`to` del listado y del reporte): se toman como días completos, y `to` incluye todo ese día. En el reporte ambos son obligatorios; en los dos casos `from` no puede ser mayor que `to`.
- **Solicitudes abiertas** (reporte por edificio): las que siguen pendientes, es decir `Abierta`, `Asignada` y `EnProgreso`. Cerradas son solo `Cerrada`; las `Cancelada` no cuentan en ninguno de los dos.
- **Qué fecha usa el reporte por edificio:** las solicitudes se filtran por su fecha de creación y el costo de visitas por la fecha de la visita. El tiempo promedio de resolución (horas, 2 decimales) es el de las solicitudes cerradas creadas en el rango. Los edificios sin movimiento aparecen con 0.
- **Carga de técnicos:** carga = solicitudes asignadas al técnico en estado `Asignada` + `EnProgreso`. "Visitas del último mes" son las de `hoy - 1 mes` en adelante. "Costo acumulado" es el total histórico de sus visitas. Solo aparecen técnicos activos.
- **Unidad inactiva:** no acepta solicitudes nuevas (`409`).
- **Más de un contrato vigente en una unidad:** no debería pasar, porque el seed lo respeta. Si pasa por datos cargados a mano, crear una solicitud responde `409` en lugar de elegir un contrato arbitrariamente.
- **Visitas:** solo se registran en solicitudes `Asignada` o `EnProgreso`, con un técnico activo. La fecha es opcional (por defecto ahora) y debe estar entre la creación de la solicitud y hoy. El costo es obligatorio y no negativo.
- **Técnico de la visita:** puede ser distinto al asignado (por ejemplo, un apoyo), siempre que esté activo.
- **Cancelar:** no requiere técnico ni visitas.
- **Seed:** las solicitudes `Asignada` y `EnProgreso` no traen visitas; solo las cerradas, que son las que la regla 5 obliga a tener.

## Estructura

```
PropertyManagement.Api/
  Controllers/     Endpoints HTTP (delgados: traducen HTTP <-> servicio)
  Services/        Reglas de negocio y consultas
  Contracts/       DTOs de entrada/salida y su validación
  Domain/          Estados y transiciones permitidas
  Models/          Entidades de EF Core
  Data/            DbContext, seed y convertidor UTC
  Migrations/      Migraciones de EF Core (incluye el procedimiento almacenado)
  Exceptions/      Excepciones de negocio
  Infrastructure/  Manejador global de errores
PropertyManagement.Api.Tests/
  Unit/            Reglas de dominio y validaciones
  Integration/     Endpoints contra SQL Server en Testcontainers
.github/workflows/ CI
```

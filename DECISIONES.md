# Decisiones técnicas

## EF Core para casi todo, T-SQL a mano para el reporte por edificio

- **EF Core** para el esquema (migraciones), las escrituras y las consultas con filtros. Da migraciones versionadas para recrear la base desde cero, consultas tipadas que se revisan al compilar, y parámetros seguros por defecto. Las consultas se proyectan directo a DTOs con `Select`, así que no se cargan entidades completas ni se dan consultas N+1, y se usa `AsNoTracking` en lecturas.
- **T-SQL a mano** para `GET /api/reports/properties-summary`, como procedimiento almacenado `[dbo].[usp_PropertiesSummary]`:
  - Es una agregación pura (`SUM`/`AVG` con `CASE`, varios `JOIN` y `GROUP BY`), donde conviene controlar exactamente el SQL que se ejecuta.
  - Las solicitudes y el costo de visitas se resumen en **dos CTEs separadas** y después se unen por edificio. Si se hiciera un solo `JOIN` solicitudes → visitas, una solicitud con 3 visitas se contaría 3 veces.
  - `LEFT JOIN` desde `Properties` hace que los edificios sin movimiento salgan con 0.
  - El SP se crea en una migración (`AddReportIndexesAndPropertiesSummaryProcedure`), así que se versiona junto con el esquema y se crea solo con `docker compose up`.
  - La API lo llama con `Database.SqlQuery<T>($"EXEC ... @From = {from}, @To = {to}")`. EF convierte los valores interpolados en parámetros, no en texto, así que no hay inyección de SQL.
- **Dapper** habría servido igual para el reporte, pero agregaba otra dependencia y otra forma de acceder a datos sin una ganancia real en este tamaño.

## Estructura del proyecto

Un solo proyecto, organizado por capas en carpetas:

```
Controllers → Services → AppDbContext (EF Core) → SQL Server
```

- **Controladores** delgados: reciben el request, llaman al servicio y regresan el código HTTP.
- **Servicios** con las reglas de negocio y las consultas.
- **Contracts:** DTOs de entrada y salida, separados de las entidades. Así no se expone el modelo de EF ni se puede hacer *over-posting*.

Con el tamaño de la prueba, separar en varios proyectos (Domain / Application / Infrastructure) agregaba ceremonia sin beneficio. Sería el siguiente paso si el sistema crece.

## Reglas de negocio: en el servicio y respaldadas por la base

| Regla | Servicio | Base de datos |
| --- | --- | --- |
| 1. Máximo un contrato vigente | Se valida al crear la solicitud; si hay más de uno, `409`. | Índice `(UnitId, StartDate, EndDate)`. El traslape de fechas no se puede expresar con un índice único. |
| 2. Solo el inquilino vigente crea solicitudes | `409` | — |
| 3. Transiciones de estado | Tabla de transiciones en `Domain/RequestStatus` | `CHECK` de valores de `Status` |
| 4. Técnico activo para asignar | `409` | — |
| 5. Cerrar con al menos una visita | `409` y se guarda `ClosedAt` | `CHECK`: `Cerrada` ⇔ `ClosedAt` no nulo |
| 6. Costo no negativo | Validación `400` | `CHECK [Cost] >= 0` |

- También hay `CHECK` para tipo de unidad, piso, especialidad, categoría, prioridad y fechas de contrato, y email único en inquilinos y técnicos.
- Las reglas viven en el servicio porque ahí dan mensajes claros. La base es la última defensa si alguien escribe directo en SQL.
- **Contrato vigente por fechas** y no con una bandera `IsActive`: una bandera se desincroniza cuando el contrato vence y nadie la actualiza. Al principio el modelo tenía la bandera; la quité para que la vigencia se calcule siempre igual.

## Errores y validación

- **Errores con `ProblemDetails` (RFC 9457)** desde un `IExceptionHandler` global:
  - `NotFoundException` → `404`.
  - `BusinessRuleException` → `409`.
  - Cualquier otra excepción → `500` sin detalles internos.
- **Validación de entrada con DataAnnotations** (`AllowedValues`, `Range`, `IValidatableObject` para reglas entre campos). `[ApiController]` responde `400` con el detalle por campo. Los mensajes están en español.

## Concurrencia y transacciones

- **Cambio de estado:** se lee la solicitud y se valida, y luego se actualiza con `ExecuteUpdateAsync ... WHERE Id = @id AND Status = @estadoLeido`.
  - Si otra petición cambió el estado entre la lectura y la escritura, se actualizan 0 filas y se responde `409`.
  - Así, dos peticiones simultáneas no pueden hacer transiciones inválidas, como cancelar algo que otro acaba de pasar a `EnProgreso`.
- **Seed:** corre en una transacción explícita porque son varios `SaveChanges` encadenados: primero edificios y unidades, después contratos, y después solicitudes y visitas, que necesitan los ids anteriores. Si algo falla a la mitad, no quedan datos incompletos que el chequeo de "ya hay datos" tome como seed terminado.
- **Escrituras de la API:** cada una es un solo `SaveChanges` o un solo `UPDATE`, que ya es atómico, así que no necesitan una transacción explícita.

## Índices para las consultas

| Índice | Para qué |
| --- | --- |
| `MaintenanceRequests (CreatedAt) INCLUDE (Status, UnitId, ClosedAt)` | Filtro por rango de fechas del listado y del resumen por edificio. El `INCLUDE` cubre las columnas que usa el SP, así que no tiene que ir a la tabla. |
| `MaintenanceRequests (TechnicianId, Status)` | Carga de técnicos: cuenta `Asignada` / `EnProgreso` por técnico. También sirve como índice de la llave foránea. |
| `Visits (TechnicianId, VisitDate) INCLUDE (Cost)` | Visitas del último mes y costo por técnico. Reemplaza al índice simple de la llave foránea. |
| `Leases (UnitId, StartDate, EndDate)` / `(TenantId, StartDate)` | Buscar el contrato vigente de una unidad y el historial del inquilino. |

Con 100 solicitudes casi no hay diferencia; están pensados para cuando las tablas crezcan. No agregué índices por cada filtro del listado (`Status`, `Priority`) porque son columnas de baja selectividad.

## Fechas en UTC

Todas las fechas se guardan en UTC. Un `ValueConverter` global marca las fechas leídas como UTC, para que el JSON siempre lleve la `Z`. Sin él, las fechas leídas de la base salían sin zona y las recién creadas sí la tenían.

## Docker y arranque

- `docker compose up` levanta SQL Server con healthcheck y después la API.
- La API aplica las migraciones y el seed al arrancar. Para una prueba es lo más simple. En producción las migraciones irían en un paso del pipeline de despliegue (un *migration bundle* o un script idempotente), no en el arranque de la app.
- La contraseña se lee de `.env`, con un valor por defecto para desarrollo, y `.env` no se versiona.

## Pruebas y CI

- **Unitarias** para lo que es lógica pura: la tabla de transiciones de `RequestStatus` (todas las permitidas y las no permitidas) y las validaciones de los contratos de entrada.
- **Integración** con `WebApplicationFactory` y **Testcontainers** con SQL Server real, no con el proveedor InMemory ni SQLite:
  - El procedimiento almacenado, los `CHECK`, `ExecuteUpdateAsync` y las migraciones solo se prueban de verdad contra SQL Server.
  - La API arranca igual que en compose: aplica migraciones y seed. Las pruebas usan los datos del seed y cada prueba que escribe crea su propia solicitud, para no depender del orden de ejecución.
- **GitHub Actions:** restaura, compila en Release, corre todas las pruebas (los runners ya traen Docker) y construye la imagen de la API para detectar si el `Dockerfile` se rompe.

## Qué haría distinto con más tiempo

- **Más pruebas:** unitarias de las reglas del servicio aisladas de la base, y una prueba de concurrencia que lance dos cambios de estado simultáneos y verifique que uno responde `409`.
- **CI:** validar que no haya cambios de modelo sin migración (`dotnet ef migrations has-pending-model-changes`).
- **Otros endpoints:** CRUD de edificios, unidades, inquilinos, contratos y técnicos, validando el traslape de contratos al crearlos (regla 1 del lado de la escritura).
- **Autenticación y autorización:** el inquilino solo ve y crea sus solicitudes, el técnico solo las suyas.
- **Logging estructurado** (Serilog) con correlación por request, y health checks.
- **Paginación por cursor** en el listado si el volumen crece, en vez de `Skip/Take`.
- Reemplazar los strings de estado, prioridad y categoría por enums con conversión a string en EF.

## Uso de herramientas de IA

Usé un asistente de IA como apoyo para generar borradores de código, revisar el enunciado contra lo implementado y redactar la documentación. Todo lo revisé, lo probé y en varios casos lo corregí:

- **Probé cada regla de negocio contra la API real en Docker:** casos 201/400/404/409 de cada endpoint, el ciclo de vida completo de una solicitud y las transiciones inválidas.
- **Comparé el resultado del procedimiento almacenado** contra un conteo hecho por separado en SQL, por edificio, para confirmar que no duplicara conteos al unir visitas.
- **Verifiqué el seed desde cero:**
  - Cantidades por estado, prioridad y categoría.
  - 0 solicitudes cerradas sin visitas.
  - 0 solicitudes sin contrato vigente.
  - Ninguna asignada al técnico inactivo.
  - Que al reiniciar no se duplicara.
- **Correcciones sobre lo generado:**
  - Una primera propuesta de control de concurrencia no tenía efecto (asignaba el valor original sin marcar la columna como token de concurrencia); la cambié por el `UPDATE ... WHERE Status = @estadoLeido`.
  - El costo de la visita tomaba 0 si no se enviaba; lo hice obligatorio.
  - Quité la bandera `IsActive` de los contratos en favor de la vigencia por fechas.
  - Corregí la inconsistencia de fechas sin `Z`.

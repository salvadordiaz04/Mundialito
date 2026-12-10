# CLAUDE.md — Mundialito (Liquidación de Siniestros)

## Arquitectura y Stack
- **Objetivo**: Refactorizar la lógica de liquidación de siniestros desde `Mundialito.LegacyClaimsWinForms` (`FrmLiquidacionSiniestro.vb`) hacia **Clean Architecture** y **Minimal API** en **.NET 11** usando **C#** y pruebas unitarias con **xUnit**.
- **Regla de dependencia**: `Domain` no puede depender de `Application`, `Infrastructure`, `Api` ni de ningún tipo de UI (`System.Windows.Forms` / WinForms). `Application` depende solo de `Domain`. `Api` (Minimal API) orquesta casos de uso vía `Application`.

## Reglas de Negocio Críticas (No Alterar)
- **Regla atípica histórica**: Para pólizas con prefijo `"POL-HIST-"` y cobertura `"Amplia"` (comparación insensible a mayúsculas/minúsculas) cuando el monto reclamado es estrictamente menor a `$2,500.00`, se debe conservar el comportamiento de negocio: truncar centavos en el cálculo base aplicable y aplicar una reducción del `50%` al deducible (`*= 0.5m`), respetando además las reglas de cliente preferente y redondeo (`MidpointRounding.AwayFromZero` a 2 decimales) según la lógica caracterizada.
- Ante cualquier duda entre "limpiar" una fórmula histórica y mantener el comportamiento del legado, **siempre prioriza la paridad de comportamiento** documentada en las pruebas de caracterización.

## Convenciones y Flujo de Trabajo
- Mantén cambios focalizados, claros y tipados de forma estricta (`nullable` habilitado en C#).
- Ejecuta `dotnet test` después de modificar lógica de dominio, aplicación o endpoints.
- Nunca expongas secretos, cadenas de conexión reales ni archivos sensibles.

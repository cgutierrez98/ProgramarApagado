---
goal: "Revisión y plan de mejoras para ProgramarApagado"
version: 1.0
date_created: 2026-04-27
last_updated: 2026-04-27
owner: "Equipo/Carlo"
status: "In progress"
tags: ["review","refactor","feature","ux"]
---

# Introduction

![Status: In progress](https://img.shields.io/badge/status-In%20progress-yellow)

Revisión rápida del repositorio `ProgramarApagado` con propuestas priorizadas de corrección, mejoras UX, persistencia y seguridad. El objetivo es ofrecer un roadmap accionable con tareas pequeñas y verificables.

## 1. Requirements & Constraints

- **REQ-001**: Mantener compatibilidad con `net9.0-windows` definida en `ProgramarApagado.csproj`.
- **REQ-002**: No introducir dependencias externas grandes sin justificar.
- **SEC-001**: Evitar ejecución insegura de comandos; proporcionar manejo de errores claro.
- **CON-001**: La app debe poder ejecutarse sin privilegios elevados (siempre que sea posible).

## 2. Implementation Steps

### Implementation Phase 1 — Quick Fixes (Low effort, high value)

- GOAL-001: Corregir bugs visuales y binding erróneo ya verificados.

| Task | Description | Completed | Date |
|------|-------------|-----------|------|
| TASK-001 | Corregir Grid.RowDefinitions/`Footer` en `MainWindow.xaml` (añadir RowDefinition) | ✅ | 2026-04-27 |
| TASK-002 | Añadir `SecondsList` en `ViewModels/MainViewModel.cs` y enlazar el ComboBox de segundos | ✅ | 2026-04-27 |
| TASK-003 | Revisar y eliminar/usar propiedades `Hours`, `Minutes`, `Seconds` (limpieza) — modificar `ViewModels/MainViewModel.cs` | |  |

Files affected: 
- `MainWindow.xaml`
- `ViewModels/MainViewModel.cs`

Validation criteria:
- La UI muestra el footer correctamente.
- El ComboBox de segundos muestra 0..59.

### Implementation Phase 2 — UX / Background behavior (Medium effort)

- GOAL-002: Permitir ejecución en segundo plano (bandeja), notificaciones y persistencia mínima.

| Task | Description | Completed | Date |
|------|-------------|-----------|------|
| TASK-004 | Implementar `NotifyIcon` (bandeja) en `MainWindow.xaml.cs` con menú: Abrir, Cancelar apagado, Salir. | | |
| TASK-005 | Mostrar notificación de aviso (por ej. 60s antes) usando `NotifyIcon.ShowBalloonTip`. | | |
| TASK-006 | Guardar último tiempo seleccionado en `Properties/Settings.settings` o archivo JSON (`assets/config.json`). | | |

Files to change:
- `MainWindow.xaml.cs` (constructor + Window_StateChanged)
- `App.xaml` / `App.xaml.cs` (posible manejo global de la bandeja)
- add `Properties/Settings.settings` or `assets/config.json`

Validation criteria:
- Al minimizar, la ventana desaparece y aparece el icono en bandeja.
- La notificación aparece a 60s del apagado.
- El último valor se carga al abrir la app.

### Implementation Phase 3 — Robust scheduling & Elevation strategy (Medium/High)

- GOAL-003: Soportar schedule persistente aunque la app cierre o no sea elevada.

Tasks:
- **TASK-007**: Si la app no tiene permisos para apagar, crear tarea programada con `schtasks.exe` como fallback (en `ViewModels/MainViewModel.StartSchedule`).
- **TASK-008**: Alternativa segura: crear un archivo `.bat` o programar `shutdown` con `schtasks` para hora específica.

Files:
- `ViewModels/MainViewModel.cs` (StartSchedule / CancelSchedule)

Validation criteria:
- Programar apagado aún si no hay elevación, usando Programador de tareas.
- `CancelSchedule` borra la tarea programada si se creó.

### Implementation Phase 4 — Packaging, Testing, Documentación (Low/Medium)

- GOAL-004: Empaquetar y documentar instalación/ejecución con y sin elevación.

Tasks:
- **TASK-009**: Crear `README.md` ampliado con uso en bandeja, permisos y comandos.
- **TASK-010**: Añadir scripts de publicación (`dotnet publish -r win-x64`) y crear `Makefile`/`ps1` de release.

Validation criteria:
- Instrucciones para publicación y ejecución claras.
- Artefacto `publish-win-x64` contiene `assets/appicon.ico` y funciona.

## 3. Alternatives

- **ALT-001**: Usar `ToastNotification` (Windows 10+) en lugar de `NotifyIcon`, pero requiere manifiesto y registro.
- **ALT-002**: Usar librería `Hardcodet.Wpf.TaskbarNotification` para bandeja (más funcionalidades), añade dependencia.

## 4. Dependencies

- **DEP-001**: Ninguna obligatoria para Phase 1.
- **DEP-002**: `System.Windows.Forms` para `NotifyIcon` (Framework assembly disponible en .NET). Decide si agregar referencia explícita.

## 5. Files

- **FILE-001**: `MainWindow.xaml` — corregido (footer row) — verificado.
- **FILE-002**: `ViewModels/MainViewModel.cs` — añadido `SecondsList` — verificado.
- **FILE-003**: `MainWindow.xaml.cs` — recomendado: añadir soporte bandeja y notificaciones.
- **FILE-004**: `App.xaml` / `App.xaml.cs` — recomendado: manejo global de temas y bandeja.

## 6. Testing

- **TEST-001**: Manual: programar 2 minutos, comprobar balloon a 60s y apagado a 0s.
- **TEST-002**: Unit test: `StartSchedule` calcula `_totalSeconds` correctamente para combinaciones de inputs.

## 7. Risks & Assumptions

- **RISK-001**: Llamadas a `shutdown` pueden requerir privilegios; fallback con `schtasks` mitigará.
- **ASSUMPTION-001**: El usuario desea funcionalidad de bandeja y notificaciones (confirmar prioridad).

## 8. Related Specifications / Further Reading

- https://learn.microsoft.com/dotnet/desktop/wpf/interop/notifyicon
- https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-exitwindowsex


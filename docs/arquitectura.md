# Arquitectura del recinto ferial

Nota de capas para la memoria. El runtime sigue el corte Core → Model → ViewModel → View. No hay contenedor de inyección: el composition root es Assemble + `new`.

## DAG de ensamblados

```
Fairground.Core          (sin UnityEngine)
        ↑
Fairground.Model         (sin UnityEngine; reglas y geometría)
        ↑
Fairground.ViewModel     (POCO; sin MonoBehaviour)
        ↑
Fairground.View          (escenas, XR, UI)
```

- **Core** nombra atracciones, planos y escenas. `AttractionCatalog.Playable` tiene cinco destinos puntuables. `AttractionScenes.RollerCoaster` nombra el taller.
- **Model** guarda partidas, progreso, vía (`TrackEditor`, `TrackStore`, `CoasterRide`) y no conoce Unity.
- **ViewModel** publica estado de selección, visita, casetas y taller (`CoasterWorkshopViewModel`). El codec JSON se inyecta desde la vista: Model y ViewModel no usan `JsonUtility`.
- **View** cablea MonoBehaviours, XR y carga de escenas. Los tests EditMode ven Core, Model y ViewModel. PlayMode ve también View.

## Flujo de escenas (carga Single)

El player abre `Fairground`. Desde el mapa, una caseta o la noria carga su escena con `LoadSceneMode.Single`. Salir suelta la ciudad y recarga `Fairground`. El taller usa el mismo modo: `AttractionExit.TryEnter(AttractionScenes.RollerCoaster)`.

Siete escenas, mismos nombres en el player:

| Escena | Papel |
|---|---|
| Fairground | Mapa, plano, parcelas, estante |
| BalloonThrow, DuckFishing, PunchingBall, BasketballHoop | Casetas con START y panel Fácil/Difícil |
| FerrisWheel | Noria; entra al apuntar |
| RollerCoaster | Taller; fuera del catálogo |

Cesium y el XR Origin se reciclan al descargar. No hay carga Additive.

Orden al entrar al taller: recordar el plano → `FairgroundVisit.Deliver` → guardar el ancla (`WorkshopAnchor.Save`, tope 5 s) → `TryEnter`. Si el guardado del ancla falla, se entra igual. Al volver: cargar el ancla y restaurar esa pose; si el ancla o `TryRestore` de esa pose fallan, se restaura el plano ya confirmado de la visita. No se reescanea la sala ni se borra el progreso.

## Visita DDOL

`FairgroundVisit` es un `DontDestroyOnLoad` que transporta un `FairgroundVisitState`. El mapa entrega la visita al confirmar el plano. La atracción o el taller la reciben al cargar. `LeaveAttraction` conserva el plano. `Close` suelta el ancla y tira la visita.

`ReturningFromWorkshop` marca la vuelta desde el taller para reponer el mapa sobre la misma superficie.

## Taller fuera del catálogo

`AttractionId` sigue en cinco valores más `None`. Está serializado en la visita. El taller no puntúa, no entra en exploración n/5 ni en el techo de 400, y no figura en `AttractionCatalog.Playable`. El estante abre `RollerCoaster` como sexto destino técnico.

La vista del taller (`CoasterWorkshop`, `WorkshopControls`) coloca la mesa, los doce botones y la malla. El ViewModel posee el editor, `coaster.json` y la simulación. `SendMessage("Center")` y `SendMessage("Exit")` siguen en el MonoBehaviour. Los nombres `Plane reference`, `Workspace` y `Tracks` no cambian.

## Persistencia

| Dato | Dónde | Qué no se guarda |
|---|---|---|
| Marcas, desbloqueos, exploración | PlayerPrefs, clave `fairground.progress.v1` | El plano / suelo |
| Diseño de la vía | `persistentDataPath/coaster.json` vía `TrackStore` | La visita en curso |
| Ancla espacial del taller | `WorkshopAnchor` + `RollerCoaster.Anchor` | Coordenadas viejas de otra escena |

Abandonar una ronda abierta no escribe progreso. El reinicio del mapa pide confirmación. El suelo vive solo en la visita DDOL.

## Casetas y fin de partida

Las cuatro casetas comparten `BoothMatchSession`: el selector permite cambiar la dificultad entre partidas y `RoundStart.Lock` la fija al iniciar cada ronda. `MatchProgressWatch` guarda el resultado sin abrir un panel flotante. Para repetir se usa el botón de inicio de la caseta. El cartel lateral «Salir» gestiona la vuelta al mapa. Globos conserva `rack.Offer` y `ApplyMotion`. Puño conserva `WaitingForArm` y el marcador. Patos conserva el crucero. Canasta conserva `ThrownMatchSession`. La noria y el taller no usan esa sesión.

`MatchProgressWatch` es el único que abre `MatchResultBanner` cuando el aviso pide anunciarse y hay récord. Los hosts enlazan las tres acciones de instancia en la tarjeta. PlayHard solo se muestra si se desbloqueó difícil.

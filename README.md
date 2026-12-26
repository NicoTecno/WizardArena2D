# WizardArena2D

> **Juego 2D de acción y mazmorras en Unity: salas con puertas, hechizos, jefes, loot, tienda y partidas guardadas.**

| | |
|---|---|
| **Tipo** | Proyecto final de curso de Unity 2D (completo) |
| **Estado** | Completo: niveles, jefes, tienda de hechizos, pantalla de victoria y script de entrega. |
| **Stack** | Unity 6 (6000.3) · C# · 2D Tilemap / Animation / Sprite · Cinemachine · TextMesh Pro · ScriptableObjects |

**Qué demuestra**

- Arquitectura de scripts por dominio: `Core`, `Rooms`, `Spells`, `Bosses`, `Interactables`, `Levels`, `UI`, `Interfaces`.
- Interfaces de comportamiento (`IDamageable`, `IBurnable`, `ISlowable`, `IKnockbackable`) y efectos de hechizo componibles (`EffectStrategy`: quemadura, cadena, empuje).
- Datos de niveles y efectos como **ScriptableObjects**; guardado de partida (`SaveData`) y flujo de escenas (`SceneFlow`).
- Jefes con múltiples partes y ataques (`LavaWurmBoss`, `BossMissileBattery`, `CentralTurret`).

### Arquitectura de un vistazo

```mermaid
flowchart TB
    GB["GameBootstrap<br/>GameState · SceneFlow · SaveData"] --> PL["PlayerController<br/>PlayerHealth"]
    GB --> LV["LevelData / LevelContext<br/>ScriptableObjects"]
    LV --> RM["RoomController<br/>RoomTrigger · RoomGate"]
    RM --> EN["EnemyAI · EnemyAttack<br/>Boss*"]
    PL --> SP["Spells<br/>EffectStrategy: Burn, Chain, Knockback"]
    SP --> EN
    EN --> LT["EnemyLoot · LootSpawner"]
    LT --> SH["SpellShop · SpellScroll"]
```

## Qué es

Un *dungeon crawler* de combate con hechizos. El jugador avanza por salas que se bloquean hasta vencer a los enemigos, consigue hechizos y botín, habla con NPC, derrota jefes y puede guardar la partida. Son ~79 scripts de C# organizados por responsabilidad.

## Estructura

```
Assets/_Project/
  Scripts/ Core · Rooms · Spells · Bosses · Interactables · Interfaces · Levels · UI · Editor
  ScriptableObjects/ Effects · Levels
  Animations/ Player · Slime · LavaSlime · Fireball · IceProjectile · Emitter · Hatch
  Level2/ Tiles · Textures        Prefabs · Palettes · Resources/Sfx · Sonidos
ArmarEntrega.ps1                 arma la carpeta de entrega (build de Windows + informe)
```

## Cómo correrlo

1. Abrir la carpeta con **Unity 6000.3.22f1** (Unity Hub).
2. Abrir `Assets/Scenes/Scene_MainMenu.unity`.
3. *Play*, o `Tools > WizardArena > Generar build de Windows` para generar el ejecutable.

## Tests

No hay tests automatizados.

## Limitaciones conocidas

- Los assets y sonidos pesan ~8 MB; conviene revisar licencias de los recursos de terceros antes de publicar una versión jugable.
- Falta publicar un build jugable (itch.io) y un GIF de gameplay.

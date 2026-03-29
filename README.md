# Práctica 3: Realidad Aumentada con Vuforia y NavMesh en Unity 6

## 1. Objetivo Alcanzado

Se ha desarrollado una **escena de realidad aumentada funcional** en Unity 6 integrando:
- **Vuforia Engine 11.4.4** para detección de marcadores (plane_place, soft_slime, turtle_code)
- **Sistema de navegación NavMesh** con desplazamiento autónomo de personajes
- **Interacción táctil** para dirigir personajes hacia puntos del escenario
- **Modelos 3D** de videojuegos (carátulas de PS4 como marcadores + personajes poligonales)

---

## 2. Descripción de la Implementación

### 2.1 Configuración de Vuforia
**Archivo: Sin archivo específico (configuración global)**

- License Key configurada en Vuforia Engine initialization
- Base de datos "GM.xml" con tres marcadores ImageTarget:
  - `plane_place`: Marcador principal (escenario)
  - `soft_slime`: Personaje Goblin_B
  - `turtle_code`: Personaje Turtle_dragon
- ARCamera como cámara principal (tag "MainCamera")

**Resolución**: Los tres ImageTargets se instancian en `SampleScene.unity` como GameObjects raíz con componente `ImageTargetBehaviour` de Vuforia.

---

### 2.2 Escenario Virtual (Marcador plane_place)
**Archivo: `Assets/Scripts/PlanePlaceScenarioBuilder.cs`**

**Qué hace:**
- Se ejecuta en `Awake()` del ImageTarget plane_place
- Crea dinámicamente un objeto "AR_Scenario" como hijo del marcador
- Genera un suelo (Cube primitivo) con:
  - Tamaño: 4.5 × 0.02 × 3.2 unidades
  - Material verde (RGB: 0.35, 0.62, 0.36)
  - BoxCollider para raycasting de input táctil
  - NavMeshSurface con BuildNavMesh() para crear la malla de navegación

**Visibilidad según tracking:**
- Desactiva/activa Renderers y Colliders manualmente (no desactiva el GameObject)
- Mantiene la NavMesh válida en memoria incluso cuando el marcador no es detectado
- El escenario solo es visible cuando `plane_place` está TRACKED

**Problemas resueltos:**
- ❌ **Problema inicial**: SetActive(false) del GameObject invalidaba la NavMesh en runtime
- ✅ **Solución**: Togglear solo Renderers y Colliders usando `ApplyTrackingVisibility()`

---

### 2.3 Personajes en Marcadores
**Archivo: No requiere script (instancias prefab en escena)**

**Estructura:**
- Goblin_B: PrefabInstance (ID 564479207) como hijo de soft_slime ImageTarget
  - Escala: 0.35
  - Rotación Y: 180°
  - LocalPosition: (0, 0, 0)

- Turtle_dragon: PrefabInstance (ID 6085859233379064326) como hijo de turtle_code ImageTarget
  - Escala: 0.35
  - Rotación: (0, 0, 0)
  - LocalPosition: (0, 0, 0) + offset en X de 0.05 para alineación visual

**Cómo aparecen:**
1. Al detectarse soft_slime → Goblin_B se vuelve visible (hijo heredita tracking del marcador)
2. Al detectarse turtle_code → Turtle_dragon se vuelve visible (ídem)
3. Los personajes permanecen anclados al marcador hasta que reciben comando de movimiento

---

### 2.4 Sistema de Navegación (NavMesh)
**Archivo: `Assets/Scripts/PlanePlaceScenarioBuilder.cs` (línea ~65)**

**Configuración:**
```csharp
NavMeshSurface surface = floor.GetComponent<NavMeshSurface>();
if (surface == null) surface = floor.AddComponent<NavMeshSurface>();
surface.collectObjects = CollectObjects.Children;
surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
surface.BuildNavMesh(); // Baked en runtime
```

**Características:**
- Malla autogenerada en runtime (no prebaked en editor)
- Basada en BoxColliders (solo el suelo tiene colisión)
- Actualización cada vez que plane_place se detecta

**NavMeshAgent de personajes:**
- Creados dinámicamente al inicializar (ver `TouchInput.cs`)
- Inicialmente desactivados (enabled = false) para anclar al marcador
- Se activan y desparan en primer toque táctil

---

### 2.5 Interacción Táctil (SetDestination)
**Archivo: `Assets/Scripts/TouchInput.cs`**

**Flujo de entrada:**
1. **Detección multiplataforma** (`TryGetPressPosition()`):
   - Editor: `Input.GetMouseButtonDown(0)`
   - Android: `Input.touchCount + Input.GetTouch(0).phase`
   - Fallback: `Touchscreen.current.primaryTouch` (Input System)

2. **Raycast desde AR Camera**:
   ```csharp
   Ray ray = arCamera.ScreenPointToRay(pressPosition);
   RaycastHit[] hits = Physics.RaycastAll(ray, 1000f);
   ```

3. **Búsqueda de Ground**:
   - Se busca en `hits[]` el collider con nombre "Ground"
   - Si se encuentra, se obtiene `hit.point` como destino

4. **Desacople y movimiento**:
   ```csharp
   DetachFromMarkerIfNeeded(agent.transform); // Libera del marcador
   if (NavMesh.SamplePosition(targetPoint, out NavMeshHit destinationHit, 1.5f))
   {
       agent.SetDestination(destinationHit.position);
   }
   ```

**Problemas resueltos:**
- ❌ **Problema 1**: Agentes creados con NavMesh inválida → Error "no valid NavMesh"
- ✅ **Solución 1**: Esperar en corrutina hasta que NavMesh.SamplePosition() retorne true (línea ~50)

- ❌ **Problema 2**: Raycast bloqueado por ImageTarget (no tocaba Ground)
- ✅ **Solución 2**: Usar `RaycastAll()` + búsqueda por nombre "Ground" (línea ~90)

- ❌ **Problema 3**: Tracking del marcador override movimiento del NavMeshAgent
- ✅ **Solución 3**: Desacoplar con `SetParent(null, true)` al primer movimiento (línea ~255)

---

## 3. Problemas Encontrados y Soluciones

### 3.1 NavMesh Inválida en Runtime
**Síntoma:** `Failed to create agent because there is no valid NavMesh` (logcat)

**Causa:** TouchInput intentaba crear NavMeshAgent antes de que PlanePlaceScenarioBuilder hubiera ejecutado BuildNavMesh()

**Solución:**
- Implementar `InitializeWhenReady()` como corrutina que espera:
  - ARCamera presente
  - Personajes encontrados
  - Ground encontrado
  - NavMesh.SamplePosition(ground.position, ...) == true
- Timeout de 15 segundos por seguridad

---

### 3.2 Scenario Desaparece (NavMesh Inválida 2)
**Síntoma:** Escenario visible funciona, pero al ocultarlo con `SetActive(false)` pierde NavMesh

**Causa:** SetActive(false) invalidaba la NavMeshData en memoria de Unity

**Solución:**
- No desactivar GameObject completo
- Togglear solo componentes visuales:
  - `scenarioRenderers[].enabled`
  - `scenarioColliders[].enabled`
- Mantener la NavMeshSurface activa permanentemente

---

### 3.3 Raycast Bloqueado por Marcador
**Síntoma:** Toque en pantalla no movía personajes ("No Ground hit")

**Causa:** RaycastHit singular retornaba al ImageTarget antes que Ground

**Solución:**
- Usar `Physics.RaycastAll()` en lugar de `Physics.Raycast()`
- Iterar `hits[]` buscando específicamente `hits[i].collider.gameObject.name == "Ground"`

---

### 3.4 Personajes "Derivan" del Marcador
**Síntoma:** Personajes no aparecían exactamente sobre sus marcadores

**Causa:** NavMeshAgent.enabled = true movía el transform antes del primer SetDestination()

**Solución:**
- `EnsureAgent()` crea el NavMeshAgent pero lo deja con `enabled = false`
- `ReleaseAgentForNavigation()` activa el agente recién en primer movimiento
- Alineación fina con offset en eje X para turtle_code (0.05f)

---

### 3.5 TouchPhase Ambiguo en Input System
**Síntoma:** Compilación fail "TouchControl does not exist"

**Causa:** Conflicto entre UnityEngine.Touch y UnityEngine.InputSystem.Touch

**Solución:**
- Usar tipos explícitos: `UnityEngine.Touch` y `UnityEngine.TouchPhase`
- Para Touchscreen usar `var` implícito para evitar tipos específicos de InputSystem

---

## 4. Estructura de Archivos

```
Assets/
├── Scripts/
│   ├── PlanePlaceScenarioBuilder.cs     [Escenario + NavMesh]
│   ├── TouchInput.cs                     [Input táctil + movimiento]
│   ├── PhysicsTypePreserver.cs          [IL2CPP stripping prevention]
│   ├── MovementDebugger.cs              [Diagnóstico en runtime]
│   ├── SceneSetup.cs                    [Setup adicional]
│   ├── DebugPanel.cs                    [UI debug minimal]
│   ├── NavMeshBuilder.cs                [Builder auxiliar]
│   └── NavMeshRandomWander.cs           [Component reutilizable]
├── Scenes/
│   └── SampleScene.unity                [Escena principal]
├── Resources/
│   └── [Modelos 3D y texturas]
└── ... [Configuración Vuforia, etc.]
```

---

## 5. Cómo Abordar Cada Requisito

| Requisito | Dónde | Resuelto |
|-----------|-------|----------|
| **Configurar Vuforia** | ProjectSettings + Vuforia initialization |  VuforiaBehaviour automático |
| **3+ Marcadores** | Assets/Vuforia/GM.xml |  plane_place, soft_slime, turtle_code |
| **Escenario en marcador** | PlanePlaceScenarioBuilder.cs:CreateScenario() |  Suelo dinámico 4.5×3.2 |
| **Personajes en marcadores** | SampleScene.unity (PrefabInstances) |  Goblin_B, Turtle_dragon |
| **NavMesh on floor** | PlanePlaceScenarioBuilder.cs:~65 |  BuildNavMesh() en Ground |
| **Interacción táctil** | TouchInput.cs:Update() + RaycastAll() |  SetDestination() en personajes |
| **Funcional en dispositivo** | Android 14 API 34 (Samsung SM-A047F) |  Testado y funcional |

---

## 6. Configuración del Proyecto

### 6.1 Graphics
- **API**: OpenGL ES 3.2 (forzado, Vulkan deshabilitado por black screen issue)
- **Backend**: IL2CPP
- **Stripping**: Enabled (con PhysicsTypePreserver.cs)

### 6.2 Vuforia
- License Key: Configurada
- Database: Vuforia/GM.xml
- ARCamera: MainCamera tag

### 6.3 AI Navigation
- Paquete: com.unity.ai.navigation (importado desde Package Manager)
- NavMeshSurface: En Ground del escenario
- NavMeshAgent: En Goblin_B y Turtle_dragon

---

## 7. Modelos 3D Utilizados

- **Marcadores**: Carátulas de videojuegos PlayStation 4
  - plane_place: Carátula decorativa para escenario
  - soft_slime: Carátula temática Goblin
  - turtle_code: Carátula temática Dragon/Tortuga

- **Personajes**: RPG Monster Duo PBR Polyart (Asset Store)
  - Goblin_B: Criatura verde, escala 0.35
  - Turtle_dragon: Monstruo grande, escala 0.35

---

## 8. Cómo Compilar y Ejecutar

### Editor (Testing)
1. Abrir proyecto en Unity 6000.3.10f1
2. File > Open Scene > Assets/Scenes/SampleScene.unity
3. Play (simula con clic de ratón en lugar de toque)

### Dispositivo Android
1. File > Build Settings
2. Platform: Android
3. Build and Run (requiere Android SDK + adb)
4. Apuntar con cámara a los marcadores
5. Tocar suelo del escenario para mover personajes

---

## 9. Notas Finales

- **Creatividad**: Se utilizaron carátulas de PS4 como marcadores en lugar de imágenes genéricas
- **Robustez**: Manejo de errores por timeout y fallbacks de Input System
- **Performance**: NavMesh generado en runtime pero cacheado en memoria
- **Compatibilidad**: Código condicionado para editor y dispositivo

---

**Autor:** Jesus Jorda Gomez
**Fecha:** 29/03/2026  
**Versión:** 1.0 Final

# 🌱 Misión Botánica — La Planta que Salva el Mundo

Videojuego educativo 2D desarrollado en **Unity 2021.3.45f2** para la asignatura **Creación de Videojuegos (Recuperación 1 – Unidad 2)**.

> **Narrativa:** En un planeta gris y sin vida cae una última semilla mágica. A lo largo de tres niveles —que representan sus fases de crecimiento— deberás guiarla para germinar, proteger su brote absorbiendo los elementos esenciales y activar el flujo de savia que hará florecer al planeta entero.

---

## 🌐 Enlace al Build Web (WebGL / HTML5)

* **Build Web publicado en itch.io:** [https://gerardomv28.itch.io/growseed](https://gerardomv28.itch.io/growseed)

---

## 🎮 Controles

El juego utiliza un esquema unificado de **Teclado y Mouse** en los tres niveles:

| Acción | Control |
| :--- | :--- |
| Mover la semilla / brote (Nivel 1 y Nivel 2) | `←` / `→`, `A` / `D` o botones táctiles `◀` `▶` (y arrastre Touch en Nivel 2) |
| Saltar (Nivel 1) | `Espacio` / `W` / `↑` o botón táctil `▲ SALTAR` |
| Elegir aura de absorción (Nivel 2) | `1` Agua · `2` Sol · `3` Tierra (o botones táctiles del HUD) |
| Pulso de raíz hacia arriba opcional (Nivel 2) | `Espacio` o botón táctil `▲ RAÍZ` |
| Intercambiar piezas (Nivel 3) | `Arrastrar y soltar` o `Clic izquierdo` en dos piezas |
| Guía y pistas (Nivel 3) | Botones en HUD (*Ver Guía*, *Pedir Pista*, *Validar Conexiones*) |
| Pausar / Reanudar | `Esc` o `P` |

---

## 🌿 Estructura de los 3 Niveles

### Nivel 1 – Exploración (*La Semilla*)
* **Objetivo:** Aprender los controles en un entorno seguro, cumplir 4 misiones guiadas paso a paso (moverse y recoger 3 gotas de agua, saltar obstáculos y recoger 3 rayos de sol, usar hongos elásticos y llegar al hoyo fértil) y lograr una victoria rápida (3–5 minutos).
* **Tutorial interactivo:** Indicadores de teclas sobre la semilla que reaccionan a tus acciones reales en tiempo real y checklist de misiones en pantalla.
* **Margen de error alto:** Caer en huecos comunes devuelve a la semilla a la plataforma anterior sin penalizar puntaje. Incluye una zona excepcional claramente señalizada (*Grieta de Sequía Profunda*) al final de un desvío opcional para permitir validar el estado de **Game Over** sin frustrar al jugador.

### Nivel 2 – Zona de Fuego (*Atrapa y Crece*)
* **Objetivo:** Mover la semilla/brote horizontalmente (`←`/`→`, `A`/`D` o arrastrando con **Touch / Mouse**) para que le caigan encima los elementos esenciales (**Agua**, **Sol** y **Tierra**) con el aura correspondiente activa y esquivar los distractores (**Smog** y **Plaga**).
* **Crecimiento visual progresivo:** Conforme absorbe elementos correctos (`0 → 10`), el personaje evoluciona visiblemente en tiempo real: **Semilla → Brote → Planta Joven → Planta con Flor**.
* **Comportamientos programados:** Caída vertical, zigzag senoidal y patrullaje horizontal con dificultad creciente conforme crece la planta.
* **Energía de raíces limitada y HUD:** Contador visible de raíces restantes (`18`), selector táctil y por teclado `[1] Agua / [2] Sol / [3] Tierra` (más pulso vertical opcional con `Espacio`), fase de crecimiento, progreso (`0/10`) y 4 hojas de vitalidad.
* **Mini-pausa educativa ("Recarga"):** Al atrapar un elemento con el aura equivocada o chocar con un distractor se penaliza puntaje y aparece una tarjeta educativa explicando la respuesta correcta.
* **Victoria y derrota:** Victoria al absorber los 10 elementos correctos y completar el crecimiento; **Game Over** al agotar las raíces o perder las 4 hojas.

### Nivel 3 – Puzzle (*Rompecabezas de 30 Piezas y Floración*)
* **Objetivo:** Armar un rompecabezas de **30 piezas (6×5)** que ilustra el ciclo completo: la **semilla en la tierra** con sus raíces (**Punto A**), el tallo, las hojas y el brote de la **flor bajo el sol** (**Punto B**).
* **Mecánica y Flujo de Savia:** Las piezas se pueden arrastrar y soltar o intercambiar con dos clics. Cada pieza colocada en su lugar correcto se fija con brillo verde y hace subir el indicador vertical de **Flujo de Savia (Punto A → Punto B)** por capas biológicas (*Semilla → Brote → Tallo → Hojas → Sol y Flor*).
* **Validación, guía y pistas causa-efecto:** Incluye vista opcional de **Imagen Guía**, botón **Validar Conexiones** (distingue piezas correctas en verde e incorrectas en rojo) y **Pedir Pista Educativa** (resalta una pieza y su destino junto con la explicación causa-efecto de esa capa).
* **Animación de Floración:** Al completar las 30 piezas, una onda luminosa de savia asciende fila por fila desde la semilla hasta el brote, desaparecen las líneas del tablero y se reproduce una **animación de floración** donde la flor abre sus pétalos bajo los rayos del sol con partículas de hojas y polen.
* **Sin presión de tiempo ni Game Over punitivo (Justificación):** De acuerdo con la rúbrica, el Nivel 3 se enfoca en el razonamiento visual y lógico y no en la velocidad. Por ello **no existe temporizador de cuenta regresiva** (el tiempo solo se registra de forma informativa al finalizar) y **no se implementa un Game Over punitivo**, permitiendo experimentar libremente y mezclar/reiniciar el rompecabezas en cualquier momento.

---

## 🧩 Estados del Juego y Menús

* **Splash Screen:** Pantalla inicial animada con el logotipo y título *Misión Botánica*.
* **Menú Principal:** `Jugar`, `Continuar` (habilitado cuando existe progreso guardado), `Opciones`, `Créditos` y `Salir`.
* **Estados en cada nivel:** `Jugar`, `Pausado` (Reanudar, Reiniciar, Opciones, Salir al menú), `Fin del Nivel` (puntaje, tiempo y acceso al siguiente nivel) y `Game Over` (Reintentar o Volver al menú; en Nivel 3 documentado como no punitivo).
* **Guardado de progreso:** Mediante `PlayerPrefs` (compatible con WebGL), almacenando el máximo nivel desbloqueado, puntajes máximos y niveles de volumen.

---

## 📁 Estructura del Proyecto

```text
Assets/
├── Editor/
│   └── MisionBotanicaBuilder.cs  # Constructor automático de escenas y BuildSettings
├── Resources/
│   ├── Audio/
│   │   ├── Music/       # Música original por escena (WAV)
│   │   └── SFX/         # Efectos de sonido originales (WAV)
│   └── Sprites/         # Sprites 2D planos originales (PNG)
├── Scenes/
│   ├── 00_Splash.unity
│   ├── 01_MainMenu.unity
│   ├── 02_Nivel1_Exploracion.unity
│   ├── 03_Nivel2_ZonaDeFuego.unity
│   └── 04_Nivel3_Puzzle.unity
└── Scripts/
    ├── Core/            # SaveSystem, AudioManager, GameState, SceneFlow, UIFactory
    ├── UI/              # SplashController, MainMenuController, HUD y Modales
    ├── Level1/          # Controlador de semilla 2D, tutorial interactivo y misiones
    ├── Level2/          # Shooter botánico, objetivos Agua/Sol/Tierra y recarga educativa
    └── Level3/          # Tablero de puzzle, nodos de savia y validador causa-efecto
```

---

## 🛠️ Cómo abrir y ejecutar el proyecto

1. Clona este repositorio:
   ```bash
   git clone https://github.com/GerardoMV28/Semilla.git
   ```
2. Ábrelo desde **Unity Hub** usando **Unity 2021.3.45f2** (o superior compatible 2021.3 LTS).
3. En la barra superior de Unity, ejecuta:
   **`Misión Botánica → Construir Todas las Escenas`**
   Esto configura la importación de sprites, construye/actualiza las 5 escenas en `Assets/Scenes/` y las registra en *Build Settings*.
4. Abre `Assets/Scenes/00_Splash.unity` y presiona **Play ▶**.

### Cómo compilar para WebGL (itch.io / GitHub Pages)
1. Ve a **File → Build Settings...**
2. Selecciona **WebGL** y haz clic en **Switch Platform**.
3. Verifica en **Player Settings → Publishing Settings** que **Decompression Fallback** esté activado (ya viene configurado por el builder).
4. Haz clic en **Build** y elige una carpeta fuera de `Assets` (por ejemplo `BuildWebGL`).
5. Comprime el contenido en `.zip` para **itch.io** (marcando *"This file will be played in the browser"*) o publícalo en **GitHub Pages**.

---

## 📜 Créditos y Licencias de Recursos

* **Autor / Desarrollo:** Gerardo Manzano (`@GerardoMV28`)
* **Motor y herramientas:** Unity 2021.3.45f2 (2D Core), C#, Visual Studio / VS Code.
* **Arte 2D (`Assets/Art/Sprites/`):** Sprites vectoriales planos generados originalmente para este proyecto — Licencia **CC0 1.0 (Autoría propia)**.
* **Música y Efectos de Sonido (`Assets/Audio/`):** Pistas musicales y efectos sintetizados originalmente para este proyecto — Licencia **CC0 1.0 (Autoría propia)**.
* **Tipografía:** Fuente integrada de Unity (`Arial.ttf` / UI estándar).

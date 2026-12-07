# videojuego-ultimoGuardabosque

**El Último Guardabosque** (título provisional) es un juego 3D en tercera persona. Eres el último guardabosque de una reserva natural y debes expulsar a las bandas de cazadores furtivos que se la han repartido.

Este documento reúne los conceptos clave del juego, la dirección de arte y cómo funciona lo que ya está hecho en Unity.

**Ir directo a:**
- [Cómo funciona el juego ahora mismo](#7-cómo-funciona-el-juego-ahora-mismo): objetivo, controles, armas, enemigos y sigilo.
- [Modelos y scripts que usa cada uno](#8-modelos-y-scripts-que-usa-cada-uno): guardabosque, cazadores, osos, armas y objetos.
- [Qué hace cada script](#9-qué-hace-cada-script).

> Las secciones 1 a 4 son la **idea completa** del juego. Lo que ya se puede jugar está en la sección 7.

---

## 1. Historia (lore)

### El mundo
La **Reserva de Valmora** fue durante décadas el último gran santuario natural del continente: varios biomas unidos por antiguos corredores de migración. Cuando el gobierno retiró la financiación, el cuerpo de guardabosques se disolvió y la reserva quedó sin protección.

### El enemigo
**El Sindicato** es una red de tráfico de fauna que aprovechó ese vacío y se repartió la reserva entre sus bandas. Cada banda:
- se especializa en un animal y en un negocio (pieles, trofeos, mascotas exóticas, medicina falsa);
- tiene **1 jefe** con personalidad y métodos propios, lugartenientes y **n subalternos** bajo su mando;
- controla un bioma.

### El protagonista
Es el único guardabosque que se negó a irse. Creció en la reserva. Su mentor, el antiguo jefe de guardabosques, desapareció mientras investigaba al Sindicato. Empieza con una cabaña, una radio vieja y un bioma casi perdido.

### El giro
A medida que libera biomas descubre que las bandas reciben ayuda desde dentro: mapas, rutas de patrulla y horarios. El traidor puede ser:
- **el mentor**, que no desapareció sino que se vendió (más personal), o
- **un funcionario** que quiere la reserva vacía de animales para venderla a una minera (villano más "sistémico").

> Decisión pendiente: elegir el traidor.

### El final
Declarar todos los biomas como zona segura no basta: hay que **exponer al Sindicato** para que la reserva recupere su protección legal.

---

## 2. Bucle de juego

1. **Explorar** un bioma ocupado por una banda.
2. **Debilitar a la banda** antes de ir a por el jefe:
   - liberar animales capturados;
   - desactivar trampas y destruir suministros;
   - capturar subalternos e interrogarlos para descubrir la guarida.
3. **Enfrentar al jefe**, con una mecánica propia de su bioma.
4. **Declarar el bioma zona segura.**
5. **Victoria:** todas las bandas eliminadas y todos los biomas declarados zona segura.

### Principios de diseño
- **No es un shooter genérico.** El guardabosque sabotea, desactiva trampas, reúne pruebas, arresta y usa dardos tranquilizantes.
- **Los animales importan.** La población de cada bioma baja mientras la banda siga activa, lo que da urgencia. Los animales rescatados pueden ayudar: un oso que ahuyenta cazadores, aves que delatan posiciones.
- **Progresión por bioma.** Cada zona liberada da algo nuevo: herramientas (dron, cámaras trampa, perro rastreador), aliados (lugareños, veterinaria, exguardabosques) o mejoras de la cabaña.
- **Jefes distintos.** El bioma dicta la pelea: persecución en lancha, duelo de francotiradores, sigilo nocturno.
- **Zonas seguras no del todo permanentes (opcional).** El Sindicato puede contraatacar, y el jugador defiende con las mejoras y aliados que haya conseguido.
- **Empezar pequeño.** Primero un solo bioma, una banda y un jefe. Si ese ciclo es divertido, el resto es contenido sobre una base que funciona.

---

## 3. Biomas y bandas (propuesta)

| Bioma | Animal emblema | Banda | Jefe y estilo |
|---|---|---|---|
| Bosque templado | Oso pardo | Los Peleteros | Cazador veterano: trampas y cepos |
| Selva | Jaguar | Los Sombra | Traficante de mascotas: redes y dardos |
| Sabana | Elefante o rinoceronte | Los Marfil | Exmilitar: vehículos y rifles de largo alcance |
| Humedal | Caimán y aves | Los Pantaneros | Contrabandista: lanchas y emboscadas |
| Montaña nevada | Leopardo de las nieves | Los Cumbre | Cazador de trofeos para millonarios: francotirador |

> Pendiente: el **tigre** ya tiene diseño (sección 5) pero no aparece en esta tabla. Hay que decidir en qué bioma vive (por ejemplo, la selva en lugar del jaguar o junto a él).

---

## 4. Dirección de arte

- **Estilo low poly facetado:** volúmenes hechos de planos grandes con sombreado por faceta y luz desde arriba a la izquierda.
- **Ambientación moderna**, no medieval: ropa táctica y de trabajo, radios, prismáticos, armas de fuego.
- **Cuerpo base robusto y compartido** por todos los humanos: hombros anchos, antebrazos y manos grandes, piernas cortas y botas grandes. Usar las mismas proporciones permite compartir esqueleto y animaciones.
- **Pose T** en las hojas de personaje, con vistas de **frente, perfil y espalda**.
- **Silueta reconocible de lejos:** cada rango y el protagonista deben distinguirse por su forma, no solo por el color.
- **Animales:** low poly en un **estilo más suave**, con esquinas biseladas, menos contraste entre facetas, paleta cálida y rayas en marrón oscuro en lugar de negro puro.

---

## 5. Personajes

### Cazadores: rangos (línea A, la elegida)

| Rango | Diseño | Rasgos y color de identificación |
|---|---|---|
| **Subalterno · Trampero** | Sudadera con capucha bajada, chaleco táctico con portacargadores, radio, pantalón cargo, guantes sin dedos, machete | Pelo negro, ojos verdes, cicatriz; grises y verde oliva |
| **Lugarteniente · Pañuelo rojo** | Chaqueta de cuero abierta, pañuelo rojo grande, vaqueros oscuros, pistolera al muslo, cartuchos en el cinturón | Pelo y barba rojos; **el rojo marca el rango** |
| **Jefe · Gabardina** | Gabardina larga con hombros reforzados, chaleco rojo, correa cruzada, cuchillo | Pelo largo negro, barba, puro, ojos amarillos; gris oscuro y rojo |

A estos rangos se suma en el juego el **Escolta**, guardaespaldas del jefe, con modelo propio.

### Protagonista: Guardabosque (propuesta B, la elegida)

**Patrulla de campo:** sombrero de ala ancha con cinta y placa, camisa verde remangada, chaleco azul marino abierto, prismáticos al cuello, cantimplora, mochila con esterilla, guantes sin dedos y botas de montaña.

- **Paleta:** verde grisáceo, azul marino y cuero marrón, con acentos **dorados** (placa y parche con un árbol en el hombro).
- **Contraste con los cazadores:** el verde y el dorado son exclusivos del guardabosque, y el sombrero y la mochila le dan una silueta única.

### Animales

| Animal | Estado |
|---|---|
| **Tigre** | Diseño hecho en estilo suave, de pie en pose neutra sobre cuatro patas, con vistas de perfil, frente y espalda. Pendiente: marcar el quiebre del corvejón en la pata trasera. |
| **Oso** | Ya está en el juego, con modelo, animaciones y rugido. Vive en libertad en su zona, y hay dos encerrados en el fuerte (ver secciones 7 y 8). |

---

## 6. Flujo de producción de assets

Los conceptos y modelos se generan con scripts de Python **fuera de este repositorio**, en la carpeta `~/Desktop/video juego/characters-ia/`:

| Ruta | Contenido |
|---|---|
| `cazadores/`, `guardabosque/`, `animales/` | Hojas de concepto en SVG y PNG |
| `generar_*.py` | Scripts que dibujan cada hoja de concepto |
| `svg_a_png.py` | Convierte los SVG a PNG |
| `modelos3d/` | Modelos 3D por personaje (guardabosque, jefe, lugarteniente, subalterno, oso, tigre, armas) |
| `generar_modelo_*.py`, `animaciones_*.py` | Scripts de modelos y animaciones |
| `generar_armas.py`, `animaciones_armas.py`, `agregar_animaciones_armas.py` | Modelos de las armas (incluido el cuchillo) y sus animaciones |
| `iconos_arma.py` | Iconos de cada arma para la rueda y el inventario |
| `modelos3d/armas/generar_sonidos*.py`, `modelos3d/mision/generar_sonidos_mision.py` | Sonidos de las armas, de las jaulas y de misión cumplida |

Lo que ya está listo se importa a `Assets/` en Unity.

---

## 7. Cómo funciona el juego ahora mismo

### El recorrido
1. **Menú principal:** botones Jugar y Salir.
2. **Cabaña:** el guardabosque empieza a las 16:00 junto a una fogata y un buzón.
3. **Buzón:** con `E` se lee la carta. Al pulsar **Aceptar misión** en la última página empieza la misión (cerrar con `Esc` no la acepta).
4. **El fuerte:** hay que cumplir dos objetivos, en el orden que se quiera:
   - acabar con los **13 cazadores**;
   - liberar a los **2 osos** enjaulados, manteniendo `E` delante de la puerta de cada jaula.
5. **Misión cumplida:** una pantalla muestra el resumen (eliminaciones silenciosas, alarmas, si fue de noche y el tiempo) y una valoración. Después se puede seguir explorando o volver al menú.

### Controles

| Tecla | Acción |
|---|---|
| `W` `A` `S` `D` | Moverse |
| Ratón | Mover la cámara |
| `Shift` | Correr (gasta resistencia). Con el catalejo: contener la respiración |
| `Ctrl` | Agacharse mientras se mantiene |
| `Espacio` | Saltar |
| Clic derecho | Apuntar |
| Clic izquierdo | Disparar o atacar con el cuchillo |
| `R` | Recargar |
| Rueda del ratón | Zoom del catalejo |
| `Tab` (mantener) | Rueda de armas |
| `I` | Inventario y accesorios |
| `E` | Interactuar: leer el correo, descansar, abrir jaulas (mantener) |
| `H` | Mostrar u ocultar la ayuda |
| `Esc` | Pausa |

### Vida y muerte
- El guardabosque tiene **100 de vida**. Tras 6 segundos sin recibir daño se recupera poco a poco.
- Si llega a cero cae al suelo y, a los 3 segundos, reaparece donde empezó con la vida llena. Los cazadores eliminados siguen eliminados.
- Los cazadores también tienen vida. Al morir sueltan su arma, que da munición de ese tipo al pasar cerca.

### Armas

| Arma | Daño | Cargador | Para qué sirve |
|---|---|---|---|
| **Cuchillo** | 55 | No usa munición | Silencioso. Elimina de un golpe por la espalda o a un enemigo dormido |
| **Pistola A** | 25 | 6 | Rápida, de corto alcance |
| **Pistola B** | 30 | 6 | Pega algo más y dispara algo más lento |
| **Mosquete** | 70 | 1 | Mucho daño, pero hay que recargar en cada tiro |
| **Rifle con catalejo** | 60 | 5 | Largo alcance, con mira a pantalla completa |
| **Cañón** | 120 | 1 | Explota en un radio de 4 m. Pesa mucho y es el más ruidoso |

### Cazadores del fuerte

| Tipo | Cantidad | Vida | Qué hace |
|---|---|---|---|
| **Subalterno** | 7 | 80 | Patrulla o vigila un puesto |
| **Vigía** | 2 | 90 | Vigila desde lo alto con rifle y no baja |
| **Escolta** | 2 | 120 | Acompaña y protege al jefe |
| **Lugarteniente** | 1 | 100 | Vigila desde una torre con rifle |
| **Jefe** | 1 | 200 | Se mueve por su zona del fuerte |

Un cazador pasa por estos estados:

**tranquilo** → **sospecha** (`?` sobre la cabeza, va a mirar) → **combate** (`!`, dispara y avisa a los compañeros cercanos) → **búsqueda** (te ha perdido) → **vuelve a lo suyo**.

### Sigilo, día y noche
- Un día completo dura **24 minutos reales**: cada minuto es una hora del juego. Es de noche de 20:00 a 6:00.
- **De noche** los cazadores ven mucho peor, salvo que el jugador esté cerca de una antorcha o una fogata encendida.
- **Tres cazadores duermen de noche:** el jefe, el guardia de las jaulas y una de las patrullas exteriores.
- **Agachado** no se hace ruido al andar y cuesta más que te vean. Correr y disparar se oye de lejos.
- **Remate silencioso:** con el cuchillo, agachado y por la espalda (o junto a un enemigo dormido), el clic izquierdo lo elimina sin dar la alarma.
- En la **fogata** de la cabaña se puede descansar con `E` hasta la noche o hasta el día, si nadie está en alerta.

> Entrar de día es posible, pero más difícil. La mejor opción es esperar a la noche.

---

## 8. Modelos y scripts que usa cada uno

Todos los humanos (guardabosque y cazadores) son modelos **Humanoid**. Por eso comparten el mismo Animator, `GuardaBosquesAnimationController`, y las mismas animaciones. El oso tiene el suyo, `OsoAnimationController`.

| Modelo | Tipo | Prefab | Scripts que lo controlan |
|---|---|---|---|
| **Guardabosque** (`guardabosque_B.fbx`) | Humanoide, jugador | `Assets/Prefabs/PlayerRig.prefab` | `PlayerController`, `PlayerHealth`, `PlayerAudio`, `PlayerEquipment`, `WeaponAnimator`, `WeaponShooter`, `MeleeAttack` |
| **Subalterno** y **Vigía** (`subalterno_A.fbx`) | Humanoide, enemigo | `Enemigo_Subalterno`, `Enemigo_Vigia` | `EnemyController`, `EnemyPerception`, `EnemyHealth`, `EnemyWeapon`, `PlayerEquipment`, `WeaponAnimator` |
| **Escolta** (`escolta.fbx`) | Humanoide, enemigo | `Enemigo_Escolta` | Los mismos que el subalterno |
| **Lugarteniente** (`lugarteniente_A.fbx`) | Humanoide, enemigo | `Enemigo_Lugarteniente` | Los mismos que el subalterno |
| **Jefe** (`jefe_A.fbx`) | Humanoide, enemigo | `Enemigo_Jefe` | Los mismos que el subalterno |
| **Oso libre** (`oso.fbx`) | Animal | `Assets/Prefabs/Oso.prefab` | `OsoController` |
| **Oso enjaulado** (`oso.fbx`) | Animal | Dentro de `Assets/Fuerte/JaulaOsos.prefab` | `OsoEnJaula` y, al quedar libre, `OsoController` |
| **Armas** (cuchillo, pistolas, mosquete, rifle y cañón) | Arma | `Assets/Prefabs/Armas/` | No llevan script: sus datos están en un `ItemData` y las usan `WeaponShooter`, `MeleeAttack` y `EnemyWeapon` |
| **Accesorios** (sombrero, mochila, prismáticos, cantimplora y cartuchera) | Objeto | `Assets/Prefabs/Accesorios/` | No llevan script: `ItemData` y `PlayerEquipment` |
| **Jaula** | Objeto | `Assets/Fuerte/JaulaOsos.prefab` | `JaulaOsos` |
| **Buzón** | Objeto | `Assets/Prefabs/Buzon.prefab` | `BuzonInteractivo` |
| **Antorcha** y **fogata** | Objeto | `Assets/Prefabs/Mundo/` | `LightSource` (y `RestPoint` en la fogata de la cabaña) |

Los prefabs de los cazadores están en `Assets/Prefabs/Enemigos/`.

---

## 9. Qué hace cada script

### Jugador (guardabosque)

**`PlayerController.cs`: movimiento.** Va en el guardabosque.
- `Update()`: caminar, correr, agacharse, saltar, aplicar la gravedad y pasar los datos al Animator.
- `UpdateStamina()`: gasta la resistencia al correr y la recupera al descansar.
- `SetCrouch()` y `CanStandUp()`: encogen la cápsula al agacharse y comprueban que no haya un techo antes de levantarse.
- `Die()`: devuelve al jugador al punto de reaparición.
- La vida **no** se controla aquí, sino en `PlayerHealth`, que llama a `Die()` cuando toca reaparecer.

**`PlayerHealth.cs`: vida y muerte.** Va en el guardabosque.
- `TakeDamage()`: resta vida al recibir un disparo y sacude la cámara.
- `Update()`: regenera la vida si pasa un rato sin daño.
- `DieAndRespawn()`: animación de caída, bloqueo de los controles, espera y reaparición.

**`PlayerAudio.cs`: sonidos del cuerpo.** Va en el guardabosque.
- Pasos sincronizados con los pies, golpe al aterrizar, jadeo al agotarse y respiración con el catalejo.

**`CameraController.cs`: cámara en tercera persona.** Va en la `Main Camera` y sigue al guardabosque.
- Gira con el ratón, se acerca al apuntar y no atraviesa paredes.
- Con el catalejo se coloca en el ojo del jugador.
- `AddRecoil()`: sube la cámara con cada disparo.

### Armas y combate

**`ItemData.cs`: ficha de un arma o accesorio.** Es un asset de datos, no va en ningún objeto.
- Guarda el nombre, icono, prefab, daño, alcance, cargador, ruido, sonidos y animaciones.
- Las fichas están en `Assets/Data/Equipamiento/`. Para crear otra: clic derecho > Create > Guardabosque > Objeto equipable.

**`PlayerEquipment.cs`: lo que se lleva puesto.** Va en el guardabosque y en los cazadores.
- `EquipWeapon()` y `UnequipWeapon()`: ponen y quitan el arma de la mano.
- `ToggleAccessory()`: pone o quita un accesorio en su hueso (cabeza, espalda, cintura...).
- `DropWeapon()`: suelta el arma al suelo (los cazadores al morir).

**`WeaponAnimator.cs`: animaciones con armas.** Va en el guardabosque y en los cazadores.
- Mueve solo brazos, manos y cabeza, para poder caminar mientras se apunta.
- `PlayFire()`, `PlayReload()` y `PlayTakedown()`: disparo, recarga y remate. Cada arma usa sus propias animaciones.

**`WeaponShooter.cs`: disparar.** Va en el guardabosque.
- Apuntar, disparar, recargar y llevar la cuenta de la munición de cada arma.
- `Fire()`: lanza el disparo desde el centro de la pantalla y avisa del ruido a los enemigos.
- `Explode()`: daño en área del cañón.
- `UpdateScope()`: zoom, balanceo y respiración del catalejo.

**`MeleeAttack.cs`: cuchillo.** Va en el guardabosque.
- `Attack()`: decide entre estocada normal y remate silencioso.
- `StabHit()`: daña a quien esté justo delante.
- `FindTakedownTarget()` y `Takedown()`: buscan a un enemigo de espaldas o dormido y lo eliminan sin dar la alarma.

| Script | Va en | Qué hace |
|---|---|---|
| `IDamageable.cs` | Ninguno (interfaz) | Regla común de todo lo que recibe daño: tener `TakeDamage()` |
| `Damageable.cs` | Caja y diana de pruebas | Vida sencilla para objetos: parpadean en rojo y caen |
| `AmmoPickup.cs` | Arma que suelta un cazador | Da munición al pasar cerca |
| `FxAutoDestroy.cs` | Fogonazo, impacto y explosión | Apaga el efecto y lo borra solo |

### Enemigos (cazadores)

**`EnemyController.cs`: el cerebro.** Va en los cazadores.
- Decide qué hacer según su papel (patrulla, guardia, vigía, jefe o escolta) y su estado.
- `UpdatePatrol()`, `UpdateGuard()` y `UpdateEscort()`: rutina normal.
- `UpdateInvestigate()`, `UpdateCombat()` y `UpdateSearch()`: reacción al jugador.
- `UpdateNightRoutine()` y `WakeUp()`: irse a dormir y despertarse.

**`EnemyPerception.cs`: vista y oído.** Va en los cazadores.
- `CheckVision()`: comprueba si ve al jugador, según distancia, ángulo, obstáculos, luz y si va agachado.
- `ListenToFootsteps()` y `HearNoise()`: oyen pasos, disparos y otros ruidos.
- `Alert()`: da la alarma y avisa a los compañeros cercanos.

**`EnemyHealth.cs`: vida y muerte.** Va en los cazadores.
- `TakeDamage()`: resta vida y parpadea en rojo.
- `Die()`: cae al suelo (o se queda tumbado si dormía), suelta el arma y deja de moverse.

**`EnemyWeapon.cs`: disparo enemigo.** Va en los cazadores.
- Usa las mismas armas que el jugador, pero con menos daño y cadencia. Acierta menos de lejos o si el jugador se mueve.

| Script | Va en | Qué hace |
|---|---|---|
| `PatrolRoute.cs` | Rutas del fuerte | Lista de puntos que recorre una patrulla |
| `EnemyAwarenessUI.cs` | HUD | Dibuja el `?` y el `!` sobre los cazadores |

### Animales (osos)

**`OsoController.cs`: oso libre.** Va en los osos.
- Descansa, se sienta, pasea por su zona y ruge.
- `EnterFlee()` y `SetFleeDestination()`: huye cuando el guardabosque se acerca.

**`OsoEnJaula.cs`: oso enjaulado.** Va en los dos osos del fuerte.
- Dentro de la jaula se sienta, se gira y ruge.
- `Liberar()`: sale por la puerta, corre fuera del fuerte y vuelve a la zona de los osos, donde pasa a controlarlo `OsoController`.

| Script | Va en | Qué hace |
|---|---|---|
| `ZonaOsos.cs` | Objeto `ZonaOsos` | Marca el área donde viven los osos |

### Misión

| Script | Va en | Qué hace |
|---|---|---|
| `MisionData.cs` | Asset de datos | Textos de la carta (`Assets/Data/Misiones/`) |
| `BuzonInteractivo.cs` | Buzón | Muestra el aviso y abre la carta con `E` |
| `MisionUI.cs` | Interfaz `MisionUI` | Muestra la carta página a página y avisa cuando se acepta la misión |
| `MisionFuerte.cs` | Objeto `MisionFuerte` | Cuenta cazadores y osos, guarda las estadísticas y decide cuándo se completa |
| `JaulaOsos.cs` | Las dos jaulas | Abre la puerta (`Abrir()`), suena el cerrojo y libera al oso |
| `MisionHud.cs` | HUD | Objetivos en pantalla, barra de "Mantén E" y pantalla de misión cumplida |

### Mundo: día, noche y música

| Script | Va en | Qué hace |
|---|---|---|
| `DayNightCycle.cs` | Objeto `CicloDiaNoche` | Avanza la hora y cambia el sol, la luna, el cielo y la niebla |
| `LightSource.cs` | Antorchas y fogatas | Se encienden de noche y hacen visible al jugador que esté cerca |
| `RestPoint.cs` | Fogata de la cabaña | Permite descansar hasta la noche o el día |
| `TimeHud.cs` | HUD | Reloj, menú de descanso y fundido a negro |
| `MusicaAmbiente.cs` | Objeto `Musica` | Cambia la música según la zona, o a la de combate si hay alarma |
| `ZonaMusica.cs` | Zonas de la cabaña y del fuerte | Indica qué música suena en esa zona |
| `GeneradorAgua.cs` | Objetos `Agua` | Crea la malla del lago y los ríos desde el editor |

### Interfaz y menús

| Script | Va en | Qué hace |
|---|---|---|
| `HudUI.cs` | HUD | Vida, resistencia, munición, mira, ayuda y avisos |
| `ScopeOverlay.cs` | Lo crea `HudUI` | Dibuja la mira del catalejo a pantalla completa |
| `InventoryUI.cs` | `InventarioUI` | Inventario para elegir arma y accesorios |
| `WeaponWheelUI.cs` | `RuedaArmasUI` | Rueda de armas; mientras está abierta el juego va a cámara lenta |
| `WeaponWheelRing.cs` | Lo crea `WeaponWheelUI` | Dibuja el anillo de la rueda |
| `PausaUI.cs` | `PausaUI` | Pausa, volver al menú y salir |
| `MenuPrincipal.cs` | Escena `Menu` | Botones Jugar y Salir |
| `KeyHints.cs` | Ninguno (ayuda) | Dibuja las teclas en los avisos |

### Herramientas del editor (no se usan al jugar)

| Script | Menú de Unity | Cuándo usarla |
|---|---|---|
| `HornearNavMeshFuerte.cs` | Herramientas > Hornear NavMesh Fuerte | Al mover muros u objetos del fuerte |
| `HornearNavMeshOsos.cs` | Herramientas > Hornear NavMesh Osos | Al cambiar el terreno de la zona de los osos |
| `HerramientasArmas.cs` | Guardabosque > Calcular torso de apuntado de las armas | Al cambiar las animaciones de apuntar |

### Cómo se conectan: dos ejemplos

**Un disparo del jugador:** `WeaponShooter` lanza el disparo → `EnemyHealth` resta vida → `EnemyPerception` oye el ruido → `EnemyController` pasa a combate → `MusicaAmbiente` pone la música de combate.

**Liberar a un oso:** `MisionHud` detecta que se mantiene `E` → `JaulaOsos` abre la puerta → `OsoEnJaula` hace salir al oso → `MisionFuerte` suma uno al objetivo → `MisionHud` actualiza la pantalla.

---

## 10. Estado del proyecto en Unity

- **Versión:** Unity 6 (`6000.3.27f1`) con **URP 17.3** y el **Input System** nuevo.
- **Para jugar:** abre `Assets/Scenes/Menu.unity` (o `SampleScene.unity` para ir directo al juego) y pulsa Play.

| Escena | Contenido |
|---|---|
| `Menu` | Menú principal |
| `SampleScene` | El juego: bosque, cabaña, zona de los osos y fuerte |
| `AnimationCharacterScene` | Pruebas de animaciones (no entra en la build) |

| Carpeta | Contenido |
|---|---|
| `Assets/Scripts/` | Scripts del juego, por tema: `Combat`, `Enemigos`, `Equipment`, `Mision`, `Mundo`, `Musica`, `Osos` y `Editor` |
| `Assets/UI/` | Pantallas (HUD, inventario, rueda, misión, pausa y menú) y algunos de sus scripts |
| `Assets/Models/`, `Assets/Animations/` | Modelos 3D y animaciones |
| `Assets/Prefabs/` | Jugador, enemigos, oso, armas, accesorios y efectos |
| `Assets/Data/` | Fichas de armas y accesorios, y textos de la misión |
| `Assets/Fuerte/` | Piezas del fuerte, jaulas y sus sonidos |
| `Assets/InputSystem_Actions.inputactions` | Teclas del juego |

---

## 11. Próximos pasos sugeridos

- [x] Importar a Unity los cazadores (subalterno, lugarteniente, jefe y escolta) con las animaciones del guardabosque.
- [x] Primera misión jugable: infiltrarse en el fuerte, acabar con los cazadores y liberar a los osos.
- [x] Día y noche, sigilo y ataque cuerpo a cuerpo.
- [ ] Jugar la misión completa de día y de noche para ajustar la dificultad.
- [ ] Completar el primer bioma (bosque templado y Los Peleteros): trampas, suministros y zona segura.
- [ ] Definir las herramientas no letales del guardabosque (dardos, arresto, desactivar trampas).
- [ ] Elegir el traidor de la historia.
- [ ] Ubicar al tigre en un bioma y cerrar la tabla de biomas y bandas.

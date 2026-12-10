# EKKE Deathrun

Egyjátékos, kétdimenziós deathrun játék Unityben. A játékos futóként megpróbál célba érni, Activatorként pedig a pálya alatti folyosóról csapdákat süt el. A többi szereplőt botok irányítják. A futók nyernek, ha legalább egyikük célba ér. Az Activator akkor nyer, ha minden futó kiesik.

## Megnyitás Unityben

1. Klónozd a repót a GitHubon megosztott ágról. A grafikai fájlokhoz Git LFS szükséges. A projektmappában futtasd a `git lfs pull` parancsot.
2. A Unity Hubban add hozzá a klónozott mappát, és nyisd meg a **Unity 6.6 (6000.6.0f1)** szerkesztővel.
3. Nyisd meg az `Assets/_Project/Scenes/Map01.unity` jelenetet, majd indítsd el a Play módot. A szerepválasztóban válaszd a Futó vagy az Activator szerepet.

## Irányítás

| Billentyű | Művelet |
|---|---|
| A / D vagy bal / jobb nyíl | Mozgás |
| Szóköz | Ugrás. Futóként a levegőben is lehet még egyszer ugrani. |
| S | Guggolás vagy csúszás |
| E | Activatorként a legközelebbi használható csapda elsütése hatótávon belül |
| Q / E | Futó váltása néző módban a játékos kiesése után |
| R | Új kör |
| Esc | Vissza a szerepválasztóhoz |

A vérhatások a szerepválasztóban kapcsolhatók ki.

## A projekt felépítése

A saját kód az `Assets/_Project/Scripts` mappában van.

- `Core`: szerepválasztás, körök indítása és győzelmi feltételek.
- `Characters`: mozgás és karakterállapot. A `RunnerMotor` mozgásszabályait a játékos vezérlése és a botok szimulációja is használja.
- `AI`: a futóbotok szenzorai és útvonaltervezése, valamint az Activator bot időzítése és viselkedési profiljai.
- `Traps`: a nyolc pályacsapda aktiválása és visszaállítása.
- `Camera`, `UI`: szerepenkénti kameranézet, néző mód, szerepválasztó és körjelzések.

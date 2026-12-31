# Трафик
Исходные модели Mint, CC0, [коллекция](https://mint.gg/free-realistic-3d-car-models).

- [Silver Sedan](https://mint.gg/free-3d-models/silver-sedan-car)
- [Black SUV](https://mint.gg/free-3d-models/black-suv)
- [Blue Hatchback](https://mint.gg/free-3d-models/blue-hatchback-car)
- [1990s Family Sedan](https://mint.gg/free-3d-models/1990s-family-sedan)

GLB можно редактировать в Blender. Сохраните исходные координаты, направление +Z и UV. Из этой папки запустите python3 convert.py с numpy, scipy, trimesh и Pillow. Он запишет геометрию, накладки дисков и основные текстуры в Assets/Resources. Колёса в оригиналах слиты с кузовом. В игре вращаются накладки дисков, центры приближённые. Шейдер Traffic использует цвет, нормали и приближённое отражение неба.

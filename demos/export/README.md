# Glossy rounded cube export

Single cube matching `demos/glossy-shapes-preview.html` defaults:

- size `0.96`, round `0.12`, segments `5`
- color `#EBEBF0`, metallic `0.58`, smoothness `0.48`

## Files

| File | Role |
|------|------|
| `glossy-rounded-cube.obj` | Mesh + UVs + normals |
| `glossy-rounded-cube.mtl` | Base color / specular (OBJ material) |

Also copied to Unity:

`Assets/Samples/glossy-rounded-cube/`

## Regenerate

```bash
python demos/export/export_glossy_cube.py
```

Or open the preview page and click **导出单个 OBJ+MTL** (downloads current slider params).

## Note

`depth` / `ao` / `edge` / `grad` are custom-shader looks and cannot fully live in `.mtl`. Import the OBJ into Unity as `Cube2` mesh, then drive look with `Chapter2` style / SoftCube if needed.

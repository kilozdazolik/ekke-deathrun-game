using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Deathrun
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tilemap), typeof(TilemapRenderer))]
    public sealed class RoleTerrainPresentation : MonoBehaviour
    {
        [SerializeField] private Tilemap runnerTerrain;
        [SerializeField] private Tilemap activatorTerrain;
        [SerializeField] private int activatorMaxRow = -4;

        private readonly Dictionary<Sprite, Tile> _visualTiles = new();

        private void Awake()
        {
            if (runnerTerrain == null || activatorTerrain == null) return;

            Tilemap source = GetComponent<Tilemap>();
            var publicCells = new List<TileChangeData>();
            var privateCells = new List<TileChangeData>();
            foreach (Vector3Int cell in source.cellBounds.allPositionsWithin)
            {
                Sprite sprite = source.GetSprite(cell);
                if (sprite == null) continue;

                // Copy the resolved sprite so connected edges still use the full terrain as neighbors.
                var visual = new TileChangeData(cell, GetVisualTile(sprite), source.GetColor(cell),
                    source.GetTransformMatrix(cell));
                (cell.y <= activatorMaxRow ? privateCells : publicCells).Add(visual);
            }

            runnerTerrain.SetTiles(publicCells.ToArray(), true);
            activatorTerrain.SetTiles(privateCells.ToArray(), true);
            GetComponent<TilemapRenderer>().enabled = false;
        }

        private Tile GetVisualTile(Sprite sprite)
        {
            if (_visualTiles.TryGetValue(sprite, out Tile tile)) return tile;

            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            _visualTiles.Add(sprite, tile);
            return tile;
        }

        private void OnDestroy()
        {
            foreach (Tile tile in _visualTiles.Values) Destroy(tile);
        }
    }
}

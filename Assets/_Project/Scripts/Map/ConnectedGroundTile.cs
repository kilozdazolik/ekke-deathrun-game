using UnityEngine;
using UnityEngine.Tilemaps;

namespace Deathrun
{
    [CreateAssetMenu(menuName = "Deathrun/Connected Ground Tile")]
    public sealed class ConnectedGroundTile : Tile
    {
        private const int EdgeCombinationCount = 16;

        [Tooltip("Sprite groups of 16 in mask order. Exposed edges: top 1, right 2, bottom 4, left 8.")]
        [SerializeField] private Sprite[] edgeSprites;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            base.GetTileData(position, tilemap, ref tileData);
            int variants = (edgeSprites?.Length ?? 0) / EdgeCombinationCount;
            if (variants == 0) return;

            // This tile belongs on a ground-only tilemap. Placeholder ground cells also connect.
            int edges = 0;
            if (tilemap.GetTile(position + Vector3Int.up) == null) edges |= 1;
            if (tilemap.GetTile(position + Vector3Int.right) == null) edges |= 2;
            if (tilemap.GetTile(position + Vector3Int.down) == null) edges |= 4;
            if (tilemap.GetTile(position + Vector3Int.left) == null) edges |= 8;

            uint hash = unchecked((uint)position.x * 73856093u ^ (uint)position.y * 19349663u);
            Sprite selected = edgeSprites[(int)(hash % (uint)variants) * EdgeCombinationCount + edges];
            if (selected != null) tileData.sprite = selected;
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            base.RefreshTile(position, tilemap);
            tilemap.RefreshTile(position + Vector3Int.up);
            tilemap.RefreshTile(position + Vector3Int.right);
            tilemap.RefreshTile(position + Vector3Int.down);
            tilemap.RefreshTile(position + Vector3Int.left);
        }
    }
}

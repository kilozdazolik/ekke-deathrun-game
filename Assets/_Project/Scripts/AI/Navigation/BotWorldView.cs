using UnityEngine;

namespace Deathrun
{
    // A világ úgy, ahogy a bot látja: a közös rács a látótéren belül, plusz a látott csapda-dobozok.
    // A látótéren kívül a bot nem tud semmiről, ott minden üresnek számít.
    public class BotWorldView
    {
        // a pontosan egymáshoz érő felületek (talp a padlón) ne számítsanak átfedésnek
        private const float Epsilon = 0.0001f;

        private BotPerception _p;
        private OccupancyMap _map;
        // a látótér cellákban: azok a cellák, amelyeknek a közepe a látótéren belül van
        private int _viewColMin, _viewColMax, _viewRowMin, _viewRowMax;
        // a látótér halálos celláit befoglaló téglalap: ezen kívül nem kell cellánként keresni
        private int _deadlyColMin, _deadlyColMax, _deadlyRowMin, _deadlyRowMax;

        public void Set(BotPerception p)
        {
            _p = p;
            _map = p.Map;
            if (_map == null) return;

            float half = OccupancyMap.CellSize * 0.5f;
            _viewColMin = _map.ColumnOf(p.View.xMin + half);
            _viewColMax = _map.ColumnOf(p.View.xMax - half);
            _viewRowMin = _map.RowOf(p.View.yMin + half);
            _viewRowMax = _map.RowOf(p.View.yMax - half);
            FindDeadlyBounds();
        }

        private void FindDeadlyBounds()
        {
            _deadlyColMin = _deadlyRowMin = int.MaxValue;
            _deadlyColMax = _deadlyRowMax = int.MinValue;

            for (int y = _viewRowMin; y <= _viewRowMax; y++)
            {
                for (int x = _viewColMin; x <= _viewColMax; x++)
                {
                    if (_map.Get(x, y) != Cell.Deadly) continue;

                    _deadlyColMin = Mathf.Min(_deadlyColMin, x);
                    _deadlyColMax = Mathf.Max(_deadlyColMax, x);
                    _deadlyRowMin = Mathf.Min(_deadlyRowMin, y);
                    _deadlyRowMax = Mathf.Max(_deadlyRowMax, y);
                }
            }
        }

        public float ViewBottom => _p.View.yMin;

        public bool IsKnown(Vector2 point) => _p.View.Contains(point);

        public bool OverlapsSolid(Rect r) => Overlaps(r, Cell.Solid, BoxKind.Solid);

        public bool OverlapsDeadly(Rect r) => Overlaps(r, Cell.Deadly, BoxKind.Deadly);

        // ennyit mozdulhat a test x irányban, mielőtt szilárd dologba ütközne
        public float SweepX(Rect body, float dx)
        {
            if (dx == 0f) return 0f;

            float allowed = dx;
            float front = dx > 0f ? body.xMax : body.xMin;

            if (_map != null)
            {
                int rowMin = _map.RowOf(body.yMin + Epsilon);
                int rowMax = _map.RowOf(body.yMax - Epsilon);
                int step = dx > 0f ? 1 : -1;
                int first = _map.ColumnOf(front + step * Epsilon);
                int last = _map.ColumnOf(front + dx);

                for (int x = first; step > 0 ? x <= last : x >= last; x += step)
                {
                    if (!ColumnBlocked(x, rowMin, rowMax)) continue;

                    float face = dx > 0f ? _map.LeftOf(x) : _map.LeftOf(x + 1);
                    allowed = face - front;
                    break;
                }
            }

            for (int i = 0; i < _p.BoxCount; i++)
            {
                DynamicBox box = _p.Boxes[i];
                if (box.Kind != BoxKind.Solid) continue;
                if (box.Rect.yMax <= body.yMin + Epsilon || box.Rect.yMin >= body.yMax - Epsilon) continue;

                float face = dx > 0f ? box.Rect.xMin : box.Rect.xMax;
                float distance = face - front;
                if (dx > 0f && distance >= -Epsilon && distance < allowed) allowed = distance;
                if (dx < 0f && distance <= Epsilon && distance > allowed) allowed = distance;
            }

            return allowed;
        }

        // ugyanez y irányban
        public float SweepY(Rect body, float dy)
        {
            if (dy == 0f) return 0f;

            float allowed = dy;
            float front = dy > 0f ? body.yMax : body.yMin;

            if (_map != null)
            {
                int colMin = _map.ColumnOf(body.xMin + Epsilon);
                int colMax = _map.ColumnOf(body.xMax - Epsilon);
                int step = dy > 0f ? 1 : -1;
                int first = _map.RowOf(front + step * Epsilon);
                int last = _map.RowOf(front + dy);

                for (int y = first; step > 0 ? y <= last : y >= last; y += step)
                {
                    if (!RowBlocked(y, colMin, colMax)) continue;

                    float face = dy > 0f ? _map.BottomOf(y) : _map.BottomOf(y + 1);
                    allowed = face - front;
                    break;
                }
            }

            for (int i = 0; i < _p.BoxCount; i++)
            {
                DynamicBox box = _p.Boxes[i];
                if (box.Kind != BoxKind.Solid) continue;
                if (box.Rect.xMax <= body.xMin + Epsilon || box.Rect.xMin >= body.xMax - Epsilon) continue;

                float face = dy > 0f ? box.Rect.yMin : box.Rect.yMax;
                float distance = face - front;
                if (dy > 0f && distance >= -Epsilon && distance < allowed) allowed = distance;
                if (dy < 0f && distance <= Epsilon && distance > allowed) allowed = distance;
            }

            return allowed;
        }

        private bool Overlaps(Rect r, Cell cell, BoxKind kind)
        {
            if (_map != null)
            {
                int colMin = _map.ColumnOf(r.xMin + Epsilon);
                int colMax = _map.ColumnOf(r.xMax - Epsilon);
                int rowMin = _map.RowOf(r.yMin + Epsilon);
                int rowMax = _map.RowOf(r.yMax - Epsilon);

                if (cell == Cell.Deadly)
                {
                    colMin = Mathf.Max(colMin, _deadlyColMin);
                    colMax = Mathf.Min(colMax, _deadlyColMax);
                    rowMin = Mathf.Max(rowMin, _deadlyRowMin);
                    rowMax = Mathf.Min(rowMax, _deadlyRowMax);
                }

                for (int y = rowMin; y <= rowMax; y++)
                {
                    for (int x = colMin; x <= colMax; x++)
                    {
                        if (CellAt(x, y) == cell) return true;
                    }
                }
            }

            for (int i = 0; i < _p.BoxCount; i++)
            {
                if (_p.Boxes[i].Kind == kind && _p.Boxes[i].Rect.Overlaps(r)) return true;
            }

            return false;
        }

        private bool ColumnBlocked(int x, int rowMin, int rowMax)
        {
            for (int y = rowMin; y <= rowMax; y++)
            {
                if (CellAt(x, y) == Cell.Solid) return true;
            }

            return false;
        }

        private bool RowBlocked(int y, int colMin, int colMax)
        {
            for (int x = colMin; x <= colMax; x++)
            {
                if (CellAt(x, y) == Cell.Solid) return true;
            }

            return false;
        }

        private Cell CellAt(int x, int y)
        {
            if (x < _viewColMin || x > _viewColMax || y < _viewRowMin || y > _viewRowMax) return Cell.Empty;
            return _map.Get(x, y);
        }
    }
}

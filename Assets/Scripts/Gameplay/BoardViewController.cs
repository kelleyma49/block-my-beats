using System.Collections.Generic;
using UnityEngine;
using Lumines.Core;
using Lumines.Skins;
using Lumines.Visualizer;

namespace Lumines.Gameplay
{
    /// <summary>
    /// Renders the 16x10 3D Lumines board, sweeping timeline bar, drop ghost preview,
    /// next-piece queue, clear burst particles, and live per-level block prefab swapping!
    /// </summary>
    public class BoardViewController : MonoBehaviour
    {
        public float CellSize = 1.0f;

        private LuminesBoard _board;
        private BlockSkinSet _activeSkin;
        private readonly BlockFactory _factory = new BlockFactory();

        private Transform _boardRoot;
        private Transform _gridBlocksRoot;
        private Transform _activePieceRoot;
        private Transform _nextQueueRoot;
        private Transform _ghostRoot;
        private Transform _fxRoot;

        private Transform _timelineBar;
        private Material _timelineBarMat;
        private Material _frameMat;
        private Material _gridLineMat;

        private readonly Dictionary<int, BlockVisualView> _gridViews = new();
        private readonly Dictionary<int, BlockVisualView> _activeViews = new();
        private readonly Dictionary<int, BlockVisualView> _nextViews = new();
        private readonly MeshRenderer[] _ghostCells = new MeshRenderer[4];
        private Material _ghostMat;

        private struct BurstParticle
        {
            public Transform Transform;
            public Material Material;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Age;
            public float Lifetime;
            public Color BaseColor;
        }

        private readonly List<BurstParticle> _particles = new();
        private Mesh _particleMesh;
        private bool _initialized;

        // Board world offset so the 16x10 grid is centered neatly around (0, 0, 0)
        private Vector3 GridOrigin => new Vector3(
            -(LuminesBoard.Width - 1) * CellSize * 0.5f,
            -(LuminesBoard.Height - 1) * CellSize * 0.5f - 0.35f,
            0f);

        public Vector3 GridToWorld(float gx, float gy, float zOffset = 0f)
        {
            Vector3 o = GridOrigin;
            return new Vector3(o.x + gx * CellSize, o.y + gy * CellSize, o.z + zOffset);
        }

        public void Initialize(LuminesBoard board, BlockSkinSet initialSkin)
        {
            _board = board;
            _activeSkin = initialSkin;

            if (!_initialized)
            {
                BuildBoardStructure();
                _initialized = true;
            }

            ApplySkin(initialSkin);
        }

        private void BuildBoardStructure()
        {
            _boardRoot = new GameObject("LuminesBoard3D").transform;
            _boardRoot.SetParent(transform, false);

            _gridBlocksRoot = CreateChild(_boardRoot, "GridBlocks");
            _activePieceRoot = CreateChild(_boardRoot, "ActivePiece");
            _nextQueueRoot = CreateChild(_boardRoot, "NextQueue");
            _ghostRoot = CreateChild(_boardRoot, "DropGhost");
            _fxRoot = CreateChild(_boardRoot, "BurstFX");

            _particleMesh = ProceduralMeshBuilder.BuildOctahedron(0.20f, 0.20f, 0.20f, "ClearParticleShard");

            // Translucent dark glass backing panel so 3D background canvas shows clearly behind blocks!
            var backPanel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backPanel.name = "BoardGlassBackdrop";
            backPanel.transform.SetParent(_boardRoot, false);
            backPanel.transform.localPosition = new Vector3(0f, -0.35f, 0.58f);
            backPanel.transform.localScale = new Vector3(LuminesBoard.Width * CellSize + 0.3f, LuminesBoard.Height * CellSize + 0.3f, 1f);
            Destroy(backPanel.GetComponent<Collider>());
            var backMat = MaterialHelper.CreateUnlitMaterial(new Color(0.02f, 0.04f, 0.09f, 0.42f), transparent: true, "BoardGlassMat");
            backPanel.GetComponent<MeshRenderer>().sharedMaterial = backMat;

            // Sleek 3D outer frame rails
            _frameMat = MaterialHelper.CreateLitMaterial(
                new Color(0.14f, 0.19f, 0.30f), new Color(0.10f, 0.38f, 0.55f), 0.7f, 0.85f, false, "BoardFrameMat");

            float boardW = LuminesBoard.Width * CellSize;
            float boardH = LuminesBoard.Height * CellSize;
            float frameThick = 0.22f;

            CreateFrameBar("FrameBottom", new Vector3(0f, -boardH * 0.5f - 0.35f - frameThick * 0.5f, 0f), new Vector3(boardW + frameThick * 2f, frameThick, 0.85f));
            CreateFrameBar("FrameTop", new Vector3(0f, boardH * 0.5f - 0.35f + frameThick * 0.5f, 0f), new Vector3(boardW + frameThick * 2f, frameThick, 0.85f));
            CreateFrameBar("FrameLeft", new Vector3(-boardW * 0.5f - frameThick * 0.5f, -0.35f, 0f), new Vector3(frameThick, boardH + frameThick * 2f, 0.85f));
            CreateFrameBar("FrameRight", new Vector3(boardW * 0.5f + frameThick * 0.5f, -0.35f, 0f), new Vector3(frameThick, boardH + frameThick * 2f, 0.85f));

            // Subtle translucent grid guide lines
            _gridLineMat = MaterialHelper.CreateUnlitMaterial(new Color(0.55f, 0.85f, 1f, 0.14f), transparent: true, "GridLineMat");
            var gridLinesParent = CreateChild(_boardRoot, "GridLines");
            for (int x = 1; x < LuminesBoard.Width; x++)
            {
                CreateGridLine(gridLinesParent,
                    new Vector3(GridOrigin.x + (x - 0.5f) * CellSize, -0.35f, 0.48f),
                    new Vector3(0.025f, boardH, 0.01f));
            }
            for (int y = 1; y < LuminesBoard.Height; y++)
            {
                CreateGridLine(gridLinesParent,
                    new Vector3(0f, GridOrigin.y + (y - 0.5f) * CellSize, 0.48f),
                    new Vector3(boardW, 0.025f, 0.01f));
            }

            // Sweeping 3D Timeline Bar
            var tlGo = new GameObject("TimelineSweepBar");
            tlGo.transform.SetParent(_boardRoot, false);
            var tlMf = tlGo.AddComponent<MeshFilter>();
            var tlMr = tlGo.AddComponent<MeshRenderer>();
            tlMf.sharedMesh = ProceduralMeshBuilder.BuildBeveledBox(0.18f, boardH + 0.85f, 1.05f, 0.04f, "TimelineBarMesh");
            _timelineBarMat = MaterialHelper.CreateUnlitMaterial(new Color(0.3f, 1f, 0.85f, 0.82f), transparent: true, "TimelineBarMat");
            tlMr.sharedMaterial = _timelineBarMat;
            _timelineBar = tlGo.transform;

            // Drop Ghost Preview (4 translucent outline cubes)
            _ghostMat = MaterialHelper.CreateUnlitMaterial(new Color(1f, 1f, 1f, 0.18f), transparent: true, "DropGhostMat");
            Mesh ghostMesh = ProceduralMeshBuilder.BuildBeveledBox(0.86f, 0.86f, 0.18f, 0.08f, "DropGhostMesh");
            for (int i = 0; i < 4; i++)
            {
                var g = new GameObject($"GhostCell_{i}");
                g.transform.SetParent(_ghostRoot, false);
                var mf = g.AddComponent<MeshFilter>();
                var mr = g.AddComponent<MeshRenderer>();
                mf.sharedMesh = ghostMesh;
                mr.sharedMaterial = _ghostMat;
                _ghostCells[i] = mr;
            }
        }

        private Transform CreateChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private void CreateFrameBar(string name, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_boardRoot, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = _frameMat;
        }

        private void CreateGridLine(Transform parent, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = _gridLineMat;
        }

        /// <summary>
        /// Replaces ALL blocks on the board, active falling piece, and next queue
        /// with the newly assigned level's BlockSkinSet prefabs!
        /// </summary>
        public void ApplySkin(BlockSkinSet newSkin)
        {
            _activeSkin = newSkin;
            if (_activeSkin == null) return;

            if (_frameMat != null)
            {
                MaterialHelper.SetBaseColor(_frameMat, _activeSkin.BoardFrameColor);
                MaterialHelper.SetEmission(_frameMat, _activeSkin.TimelineBarColor * 0.25f);
            }

            if (_gridLineMat != null)
            {
                Color gl = _activeSkin.TimelineBarColor;
                gl.a = 0.14f;
                MaterialHelper.SetBaseColor(_gridLineMat, gl);
            }

            // Destroy existing views so next Sync rebuilds every block with the new level's prefabs!
            ClearViewDict(_gridViews);
            ClearViewDict(_activeViews);
            ClearViewDict(_nextViews);

            if (_board != null)
            {
                SyncAllViews(0f, 0f, 0, false, Time.time);
            }
        }

        private void ClearViewDict(Dictionary<int, BlockVisualView> dict)
        {
            foreach (var kvp in dict)
            {
                if (kvp.Value != null) Destroy(kvp.Value.gameObject);
            }
            dict.Clear();
        }

        public void SyncAllViews(float beatPulse, float beatPhase, int beatIndex, bool isOddBeat, float time)
        {
            if (_board == null || _activeSkin == null) return;

            float dt = Time.deltaTime;
            SyncGridBlocks(beatPulse, beatPhase, beatIndex, isOddBeat, time, dt);
            SyncActivePiece(beatPulse, beatPhase, beatIndex, isOddBeat, time);
            SyncNextQueue(beatPulse, beatPhase, beatIndex, isOddBeat, time);
            UpdateTimelineBar(beatPulse, time);
            UpdateParticles(dt);
        }

        private void SyncGridBlocks(float beatPulse, float beatPhase, int beatIndex, bool isOddBeat, float time, float dt)
        {
            var aliveIds = new HashSet<int>();

            for (int x = 0; x < LuminesBoard.Width; x++)
            {
                for (int y = 0; y < LuminesBoard.TotalHeight; y++)
                {
                    var cell = _board.GetCell(x, y);
                    if (cell == null) continue;

                    aliveIds.Add(cell.Id);
                    if (!_gridViews.TryGetValue(cell.Id, out var view) || view == null)
                    {
                        view = _factory.CreateBlockVisual(cell, _activeSkin, _gridBlocksRoot);
                        _gridViews[cell.Id] = view;
                    }

                    // Smooth independent gravity fall animation
                    cell.VisualYOffset = Mathf.MoveTowards(cell.VisualYOffset, 0f, dt * 22f);
                    view.transform.localPosition = GridToWorld(x, y + cell.VisualYOffset, 0f);
                    view.UpdateVisual(beatPulse, beatPhase, beatIndex, isOddBeat, time);
                }
            }

            // Remove destroyed cells
            var stale = new List<int>();
            foreach (var kvp in _gridViews)
            {
                if (!aliveIds.Contains(kvp.Key))
                {
                    if (kvp.Value != null) Destroy(kvp.Value.gameObject);
                    stale.Add(kvp.Key);
                }
            }
            foreach (int id in stale) _gridViews.Remove(id);
        }

        private void SyncActivePiece(float beatPulse, float beatPhase, int beatIndex, bool isOddBeat, float time)
        {
            var aliveIds = new HashSet<int>();
            var piece = _board.ActivePiece;

            if (piece != null)
            {
                for (int dx = 0; dx <= 1; dx++)
                {
                    for (int dy = 0; dy <= 1; dy++)
                    {
                        var cell = piece.GetLocal(dx, dy);
                        aliveIds.Add(cell.Id);

                        if (!_activeViews.TryGetValue(cell.Id, out var view) || view == null)
                        {
                            view = _factory.CreateBlockVisual(cell, _activeSkin, _activePieceRoot);
                            _activeViews[cell.Id] = view;
                        }

                        view.transform.localPosition = GridToWorld(piece.X + dx, piece.Y + dy, -0.05f);
                        view.UpdateVisual(beatPulse, beatPhase, beatIndex, isOddBeat, time);
                    }
                }

                UpdateDropGhost(piece);
            }
            else
            {
                for (int i = 0; i < 4; i++) _ghostCells[i].gameObject.SetActive(false);
            }

            var stale = new List<int>();
            foreach (var kvp in _activeViews)
            {
                if (!aliveIds.Contains(kvp.Key))
                {
                    if (kvp.Value != null) Destroy(kvp.Value.gameObject);
                    stale.Add(kvp.Key);
                }
            }
            foreach (int id in stale) _activeViews.Remove(id);
        }

        private void UpdateDropGhost(ActivePiece piece)
        {
            int idx = 0;
            for (int dx = 0; dx <= 1; dx++)
            {
                int col = piece.X + dx;
                int landingY = 0;
                for (int y = Mathf.Min(piece.Y, LuminesBoard.TotalHeight - 1); y >= 0; y--)
                {
                    if (_board.GetCell(col, y) != null)
                    {
                        landingY = y + 1;
                        break;
                    }
                }

                for (int dy = 0; dy <= 1; dy++)
                {
                    var ghost = _ghostCells[idx++];
                    int gy = landingY + dy;
                    bool show = gy < LuminesBoard.Height;
                    ghost.gameObject.SetActive(show);
                    if (show)
                    {
                        ghost.transform.localPosition = GridToWorld(col, gy, 0.35f);
                    }
                }
            }
        }

        private void SyncNextQueue(float beatPulse, float beatPhase, int beatIndex, bool isOddBeat, float time)
        {
            var aliveIds = new HashSet<int>();
            float queueBaseX = LuminesBoard.Width + 1.15f;
            int slot = 0;

            foreach (var piece in _board.NextQueue)
            {
                float slotY = LuminesBoard.Height - 2.1f - slot * 2.55f;
                float scale = slot == 0 ? 0.78f : 0.66f;

                for (int dx = 0; dx <= 1; dx++)
                {
                    for (int dy = 0; dy <= 1; dy++)
                    {
                        var cell = piece.GetLocal(dx, dy);
                        aliveIds.Add(cell.Id);

                        if (!_nextViews.TryGetValue(cell.Id, out var view) || view == null)
                        {
                            view = _factory.CreateBlockVisual(cell, _activeSkin, _nextQueueRoot);
                            view.transform.localScale = Vector3.one * scale;
                            _nextViews[cell.Id] = view;
                        }

                        view.transform.localPosition = GridToWorld(queueBaseX + dx * scale, slotY + dy * scale, 0f);
                        view.UpdateVisual(beatPulse, beatPhase, beatIndex, isOddBeat, time);
                    }
                }

                slot++;
                if (slot >= 3) break;
            }

            var stale = new List<int>();
            foreach (var kvp in _nextViews)
            {
                if (!aliveIds.Contains(kvp.Key))
                {
                    if (kvp.Value != null) Destroy(kvp.Value.gameObject);
                    stale.Add(kvp.Key);
                }
            }
            foreach (int id in stale) _nextViews.Remove(id);
        }

        private void UpdateTimelineBar(float beatPulse, float time)
        {
            if (_timelineBar == null || _board == null || _activeSkin == null) return;

            float worldX = GridOrigin.x + (_board.TimelineX - 0.5f) * CellSize;
            _timelineBar.localPosition = new Vector3(worldX, -0.35f, -0.18f);

            float widthScale = 1f + beatPulse * 0.45f + (_board.IsOverdriveActive ? 0.65f : 0f);
            _timelineBar.localScale = new Vector3(widthScale, 1f, 1f);

            Color barColor = _activeSkin.TimelineBarColor;
            if (_board.IsTimelineFrozen)
            {
                barColor = new Color(0.45f, 0.96f, 1f, 0.95f); // Cryo cyan when frozen!
            }
            else if (_board.TimelineDirection < 0)
            {
                barColor = new Color(1f, 0.22f, 0.95f, 0.95f); // Neon magenta when reversing!
            }
            else if (_board.IsOverdriveActive)
            {
                barColor = new Color(1f, 0.65f, 0.12f, 0.95f); // Blazing amber in Overdrive!
            }
            else
            {
                barColor.a = 0.72f + beatPulse * 0.25f;
            }

            MaterialHelper.SetBaseColor(_timelineBarMat, barColor);
        }

        public void SpawnClearBursts(ClearReport report)
        {
            if (report.ClearedCells == null || _activeSkin == null) return;

            foreach (var info in report.ClearedCells)
            {
                Vector3 pos = GridToWorld(info.X, info.Y, -0.2f);
                Color c = info.Cause == SpecialEventKind.Bomb
                    ? new Color(1f, 0.35f, 0.12f)
                    : info.Cause == SpecialEventKind.ColorDrain
                        ? new Color(0.65f, 0.38f, 1f)
                        : _activeSkin.ResolveBaseColor(info.Color);

                SpawnBurstAt(pos, c, count: 4);
            }
        }

        public void SpawnSpecialBurst(int gx, int gy, Color color, int count = 8)
        {
            SpawnBurstAt(GridToWorld(gx, gy, -0.25f), color, count);
        }

        private void SpawnBurstAt(Vector3 worldPos, Color color, int count)
        {
            if (_particles.Count > 180) return;

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("BurstShard");
                go.transform.SetParent(_fxRoot, false);
                go.transform.localPosition = worldPos;

                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mf.sharedMesh = _particleMesh;
                var mat = MaterialHelper.CreateUnlitMaterial(color, transparent: true);
                mr.sharedMaterial = mat;

                Vector3 vel = new Vector3(
                    Random.Range(-4.5f, 4.5f),
                    Random.Range(1.0f, 6.2f),
                    Random.Range(-3.5f, 1.5f));

                _particles.Add(new BurstParticle
                {
                    Transform = go.transform,
                    Material = mat,
                    Velocity = vel,
                    Spin = new Vector3(Random.Range(-360f, 360f), Random.Range(-360f, 360f), Random.Range(-360f, 360f)),
                    Age = 0f,
                    Lifetime = Random.Range(0.45f, 0.85f),
                    BaseColor = color
                });
            }
        }

        private void UpdateParticles(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Age += dt;
                if (p.Age >= p.Lifetime)
                {
                    if (p.Transform != null) Destroy(p.Transform.gameObject);
                    if (p.Material != null) Destroy(p.Material);
                    _particles.RemoveAt(i);
                    continue;
                }

                p.Velocity.y -= 11f * dt;
                p.Transform.localPosition += p.Velocity * dt;
                p.Transform.Rotate(p.Spin * dt, Space.Self);

                float remain = 1f - (p.Age / p.Lifetime);
                p.Transform.localScale = Vector3.one * (remain * 1.15f);
                Color c = p.BaseColor;
                c.a = remain;
                MaterialHelper.SetBaseColor(p.Material, c);

                _particles[i] = p;
            }
        }
    }
}

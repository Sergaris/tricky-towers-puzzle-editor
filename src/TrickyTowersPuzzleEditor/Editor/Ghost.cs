using System.Collections.Generic;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Editor
{
    /// <summary>
    /// Semi-transparent obstacle preview + solid markers for placed cells (SPEC Ghost preview).
    /// Prefab family FLOOR_PUZZLE_PRO_PIECE_n; colliders disabled immediately then destroyed;
    /// layer set to tower camera layer via WBTools.SetLayerRecursively (B3).
    /// </summary>
    internal sealed class Ghost
    {
        private GameObject _ghostGo;
        private readonly List<GameObject> _placedMarkers = new List<GameObject>(16);
        private int _loadedVariant = -1;
        private int _towerLayer;
        private bool _layerSet;
        private bool _cursorWasVisible;
        private CursorLockMode _cursorLock;

        public void SetTowerLayer(int layer)
        {
            if (_layerSet && _towerLayer == layer) return;
            _towerLayer = layer;
            _layerSet = true;
            ApplyLayerToExisting();
        }

        public void EnsureCursorForEditor()
        {
            _cursorWasVisible = Cursor.visible;
            _cursorLock = Cursor.lockState;
            ShowCursorForEditor();
        }

        /// <summary>Show cursor without rewriting the restore baseline (N1: after PauseMenu hides it).</summary>
        public void ShowCursorForEditor()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void RestoreCursor()
        {
            Cursor.visible = _cursorWasVisible;
            Cursor.lockState = _cursorLock;
        }

        /// <summary>Drawn above tower/brick sprites (sortingOrder + z toward camera).</summary>
        private const int GhostSortingOrder = 32000;
        private const float GhostZ = -1f;

        public void UpdateGhost(float x, int y, int variant, bool valid)
        {
            EnsureGhost(variant);
            if (_ghostGo == null) return;
            // z toward camera so red/green ghost is not hidden behind tower sprites (round-10).
            _ghostGo.transform.position = new Vector3(x, y, GhostZ);
            _ghostGo.SetActive(true);
            Color tint = valid
                ? new Color(0.3f, 1f, 0.3f, 0.55f)
                : new Color(1f, 0.25f, 0.25f, 0.55f);
            ApplyTint(_ghostGo, tint);
            BringSpritesToFront(_ghostGo);
        }

        public void HideGhost()
        {
            if (_ghostGo != null) _ghostGo.SetActive(false);
        }

        public void SyncPlacedMarkers(IList<Logic.PlacedBlock> placed, int rowMin, int rowMax,
            Logic.GridSpec grid, GameObject worldContainer)
        {
            // Only when the tower layer changes — not every frame (round-2 polish).
            if (worldContainer != null)
                SetTowerLayer(worldContainer.layer);

            Logic.GridSpec g = grid ?? Logic.GridSpec.Vanilla;
            while (_placedMarkers.Count < placed.Count)
            {
                GameObject go = InstantiateVariant(placed[_placedMarkers.Count].Variant);
                if (go != null) _placedMarkers.Add(go);
                else break;
            }
            while (_placedMarkers.Count > placed.Count)
            {
                int last = _placedMarkers.Count - 1;
                DestroySafe(_placedMarkers[last]);
                _placedMarkers.RemoveAt(last);
            }
            for (int i = 0; i < placed.Count && i < _placedMarkers.Count; i++)
            {
                GameObject go = _placedMarkers[i];
                if (go == null) continue;
                go.transform.position = new Vector3(placed[i].X, placed[i].Y, GhostZ);
                go.SetActive(true);
                bool ok = Logic.ObstacleGrid.IsInsideDomain(placed[i].X, placed[i].Y, rowMin, rowMax, g)
                          && !Validity.IsOccupiedByTower(placed[i].X, placed[i].Y, worldContainer);
                ApplyTint(go, ok
                    ? new Color(1f, 1f, 1f, 0.9f)
                    : new Color(1f, 0.25f, 0.25f, 0.85f));
                BringSpritesToFront(go);
            }
        }

        public void DestroyAll()
        {
            DestroySafe(_ghostGo);
            _ghostGo = null;
            for (int i = 0; i < _placedMarkers.Count; i++)
                DestroySafe(_placedMarkers[i]);
            _placedMarkers.Clear();
            _loadedVariant = -1;
        }

        private void EnsureGhost(int variant)
        {
            if (_ghostGo != null && _loadedVariant == variant) return;
            DestroySafe(_ghostGo);
            _ghostGo = null;
            _ghostGo = InstantiateVariant(variant);
            _loadedVariant = variant;
        }

        private GameObject InstantiateVariant(int variant)
        {
            if (variant < 1) variant = 1;
            if (variant > 11) variant = 11;
            string name = "FLOOR_PUZZLE_PRO_PIECE_" + variant;
            GameObject go = null;
            try
            {
                ResourceManager rm = Singleton<ResourceManager>.instance;
                if (rm != null)
                    go = rm.InstantiateByName(name);
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("[ghost] InstantiateByName(" + name + ") failed: " + e.Message);
            }
            if (go == null)
                go = new GameObject("PuzzleEditorGhost_" + variant);

            // Disable colliders immediately (Destroy is end-of-frame — would poison OverlapBox / bricks) (B3).
            StripPhysicsImmediate(go);
            ApplyTowerLayer(go);
            BringSpritesToFront(go);
            Object.DontDestroyOnLoad(go);
            return go;
        }

        private static void BringSpritesToFront(GameObject go)
        {
            if (go == null) return;
            SpriteRenderer[] srs = go.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i] == null) continue;
                srs[i].sortingOrder = GhostSortingOrder;
            }
        }

        private void ApplyTowerLayer(GameObject go)
        {
            if (go == null || !_layerSet) return;
            try
            {
                WBTools.SetLayerRecursively(go, _towerLayer);
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("[ghost] SetLayerRecursively failed: " + e.Message);
                go.layer = _towerLayer;
            }
        }

        private void ApplyLayerToExisting()
        {
            ApplyTowerLayer(_ghostGo);
            for (int i = 0; i < _placedMarkers.Count; i++)
                ApplyTowerLayer(_placedMarkers[i]);
        }

        private static void StripPhysicsImmediate(GameObject go)
        {
            if (go == null) return;
            Collider2D[] cols = go.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] == null) continue;
                cols[i].enabled = false;
                Object.Destroy(cols[i]);
            }
            Rigidbody2D[] rbs = go.GetComponentsInChildren<Rigidbody2D>(true);
            for (int i = 0; i < rbs.Length; i++)
            {
                if (rbs[i] == null) continue;
                rbs[i].simulated = false;
                Object.Destroy(rbs[i]);
            }
        }

        private static void DestroySafe(GameObject go)
        {
            if (go == null) return;
            StripPhysicsImmediate(go);
            Object.Destroy(go);
        }

        private static void ApplyTint(GameObject go, Color color)
        {
            if (go == null) return;
            SpriteRenderer[] srs = go.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i] != null) srs[i].color = color;
            }
        }
    }
}

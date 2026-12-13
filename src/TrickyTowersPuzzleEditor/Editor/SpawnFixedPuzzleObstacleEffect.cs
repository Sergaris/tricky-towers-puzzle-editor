using UnityEngine;

namespace TrickyTowersPuzzleEditor.Editor
{
    /// <summary>
    /// Replicates SpawnPuzzleObstacleEffect._Start with a fixed FLOOR_PUZZLE_PRO_PIECE_n (M3).
    /// Same TowerPiece / RequestWorldObject path as vanilla, but no random decorative grass (50% GRASS_n).
    /// </summary>
    internal sealed class SpawnFixedPuzzleObstacleEffect : AbstractEffect
    {
        private readonly AbstractGameController _gameController;
        private readonly Tower _tower;
        private readonly GameObject _gameWorldContainer;
        private readonly Vector3 _position;
        private readonly int _variant;

        public SpawnFixedPuzzleObstacleEffect(
            AbstractGameController gameController,
            Tower tower,
            GameObject gameWorldContainer,
            Vector3 position,
            int variant)
            : base(false, null)
        {
            _gameController = gameController;
            _tower = tower;
            _gameWorldContainer = gameWorldContainer;
            _position = position;
            _variant = variant < 1 ? 1 : (variant > 11 ? 11 : variant);
        }

        protected override void _Start()
        {
            TowerPart towerPart = new TowerPiece("PUZZLE_PIECE_SPAWN", _gameWorldContainer);
            towerPart.ignoreInHeightCalculations = true;
            string resource = "FLOOR_PUZZLE_PRO_PIECE_" + _variant;
            _gameController.RequestWorldObject(towerPart, resource, _position, _gameWorldContainer.layer);
            _tower.AddTowerPart(towerPart);
            // Skip decorative grass (cosmetic); gameplay is the tower part.
            _CompleteAndFinish();
        }
    }
}

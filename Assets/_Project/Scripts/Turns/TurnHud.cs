using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Turns
{
    public sealed class TurnHud : MonoBehaviour
    {
        [SerializeField] private TurnMovement movement;
        [SerializeField] private Button endTurnButton;
        [SerializeField] private Text remainingLabel;

        private void Awake()
        {
            endTurnButton.onClick.AddListener(movement.EndTurn);
        }

        private void OnDestroy()
        {
            if (endTurnButton != null)
                endTurnButton.onClick.RemoveListener(movement.EndTurn);
        }

        private void Update()
        {
            remainingLabel.text = movement.RemainingMeters.ToString("0.0") + " m";
        }
    }
}

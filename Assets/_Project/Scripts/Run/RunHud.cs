using System;
using Dungeon.Combat;
using UnityEngine;

namespace Dungeon.Run
{
    public sealed class RunHud : MonoBehaviour
    {
        public const string Goal = "Derrota al ocupante del salón";

        static readonly Color Panel = new Color(0.08f, 0.07f, 0.06f, 0.92f);
        static readonly Color Ink = new Color(0.95f, 0.93f, 0.90f, 1f);
        static readonly Color Muted = new Color(0.85f, 0.80f, 0.72f, 1f);
        static readonly Color Accent = new Color(0.55f, 0.23f, 0.16f, 1f);
        static readonly Color AccentHot = new Color(0.68f, 0.32f, 0.22f, 1f);
        static readonly Color AccentPressed = new Color(0.40f, 0.16f, 0.12f, 1f);
        static readonly Color Shade = new Color(0.05f, 0.04f, 0.04f, 0.78f);
        static readonly Color Victory = new Color(0.91f, 0.84f, 0.69f, 1f);
        static readonly Color Defeat = new Color(0.88f, 0.48f, 0.38f, 1f);

        private RunLoop loop;
        private Font font;
        private Sprite sprite;
        private UnityEngine.UI.Text goalLabel;
        private UnityEngine.UI.Text walkerLabel;
        private UnityEngine.UI.Text occupantLabel;
        private UnityEngine.UI.Text bannerLabel;
        private GameObject bannerRoot;
        private UnityEngine.UI.Button attackButton;
        private UnityEngine.UI.Button retryButton;

        public string GoalText => goalLabel != null ? goalLabel.text : "";
        public bool BannerVisible => bannerRoot != null && bannerRoot.activeSelf;
        public string BannerText => bannerLabel != null && bannerRoot != null && bannerRoot.activeSelf ? bannerLabel.text : "";
        public UnityEngine.UI.Button AttackButton => attackButton;
        public UnityEngine.UI.Button RetryButton => retryButton;

        public void Build(RunLoop run)
        {
            loop = run;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            var texture = Texture2D.whiteTexture;
            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));

            var canvasObject = new GameObject("RunHud", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var board = CreateImage("Board", canvasObject.transform, Panel);
            AnchorTopLeft(board.rectTransform, new Vector2(32f, -32f), new Vector2(560f, 228f));

            goalLabel = CreateText("Goal", board.transform, Goal, 28, Ink, TextAnchor.MiddleLeft);
            AnchorTopLeft(goalLabel.rectTransform, new Vector2(16f, -16f), new Vector2(528f, 40f));

            walkerLabel = CreateText("WalkerHitPoints", board.transform, "", 24, Ink, TextAnchor.MiddleLeft);
            AnchorTopLeft(walkerLabel.rectTransform, new Vector2(16f, -64f), new Vector2(528f, 36f));

            occupantLabel = CreateText("OccupantHitPoints", board.transform, "", 24, Muted, TextAnchor.MiddleLeft);
            AnchorTopLeft(occupantLabel.rectTransform, new Vector2(16f, -108f), new Vector2(528f, 36f));

            attackButton = CreateButton("AttackButton", board.transform, "Atacar", AttackOccupant);
            AnchorTopLeft(attackButton.GetComponent<RectTransform>(), new Vector2(16f, -160f), new Vector2(200f, 48f));

            bannerRoot = new GameObject("EndBanner", typeof(RectTransform));
            bannerRoot.transform.SetParent(canvasObject.transform, false);
            Stretch(bannerRoot.GetComponent<RectTransform>());
            var shade = CreateImage("Shade", bannerRoot.transform, Shade);
            Stretch(shade.rectTransform);
            var card = CreateImage("Card", bannerRoot.transform, Panel);
            AnchorCenter(card.rectTransform, new Vector2(440f, 200f));
            bannerLabel = CreateText("Banner", card.transform, "", 36, Victory, TextAnchor.MiddleCenter);
            AnchorTopLeft(bannerLabel.rectTransform, new Vector2(24f, -28f), new Vector2(392f, 64f));
            retryButton = CreateButton("RetryButton", card.transform, "Reintentar", loop.Restart);
            AnchorTopLeft(retryButton.GetComponent<RectTransform>(), new Vector2(120f, -116f), new Vector2(200f, 48f));
            bannerRoot.SetActive(false);

            loop.StateChanged += OnState;
            loop.Walker.HitPointsChanged += RefreshHitPoints;
            loop.Occupant.HitPointsChanged += RefreshHitPoints;
            RefreshHitPoints();
        }

        private void OnDestroy()
        {
            if (loop != null)
            {
                loop.StateChanged -= OnState;
                if (loop.Walker != null)
                    loop.Walker.HitPointsChanged -= RefreshHitPoints;
                if (loop.Occupant != null)
                    loop.Occupant.HitPointsChanged -= RefreshHitPoints;
            }

            if (attackButton != null)
                attackButton.onClick.RemoveListener(AttackOccupant);
            if (retryButton != null && loop != null)
                retryButton.onClick.RemoveListener(loop.Restart);
            if (sprite != null)
                Destroy(sprite);
        }

        private void AttackOccupant()
        {
            loop.AttackOccupant();
        }

        private void OnState(RunState state)
        {
            var ended = state != RunState.Running;
            bannerRoot.SetActive(ended);
            if (!ended)
                return;

            bannerLabel.text = state == RunState.Won ? "Victoria" : "Derrota";
            bannerLabel.color = state == RunState.Won ? Victory : Defeat;
        }

        private void RefreshHitPoints()
        {
            var walker = loop.Walker;
            var occupant = loop.Occupant;
            walkerLabel.text = StatusLine(walker);
            occupantLabel.text = StatusLine(occupant);
        }

        private static string StatusLine(Combatant combatant)
        {
            var line = combatant.DisplayName + "  " + combatant.HitPoints + "/" + combatant.MaxHitPoints;
            if (combatant.WeaponName.Length > 0)
                line += "   " + combatant.WeaponName + "  " + combatant.ReachMeters.ToString("0.0") + " m";
            return line;
        }

        private UnityEngine.UI.Image CreateImage(string objectName, Transform parent, Color color)
        {
            var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            imageObject.transform.SetParent(parent, false);
            var image = imageObject.GetComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = objectName == "Shade";
            return image;
        }

        private UnityEngine.UI.Text CreateText(string objectName, Transform parent, string value, int size, Color color, TextAnchor anchor)
        {
            var textObject = new GameObject(objectName, typeof(RectTransform), typeof(UnityEngine.UI.Text));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<UnityEngine.UI.Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private UnityEngine.UI.Button CreateButton(string objectName, Transform parent, string label, UnityEngine.Events.UnityAction click)
        {
            var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            buttonObject.transform.SetParent(parent, false);
            var image = buttonObject.GetComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = true;
            var button = buttonObject.GetComponent<UnityEngine.UI.Button>();
            var colors = button.colors;
            colors.normalColor = Accent;
            colors.highlightedColor = AccentHot;
            colors.pressedColor = AccentPressed;
            colors.selectedColor = AccentHot;
            colors.disabledColor = new Color(0.30f, 0.28f, 0.26f, 0.6f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            var text = CreateText(objectName + "Label", buttonObject.transform, label, 22, Ink, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            return button;
        }

        static void AnchorTopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        static void AnchorCenter(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }
    }
}

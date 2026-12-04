using UnityEngine;

namespace BusJam
{
    public class GameCatalog : ScriptableObject
    {
        public LevelDataSO[] levels;
        public VehicleArt[] vehicles;
        public VehicleSkinSet[] skinSets;
        // public Sprite background, passenger, exhaust;
        // public Font font;
        public Material greenVehicleMaterial;
        public BusController busPrefab;
        public PassengerController passengerPrefab;
        public ParticleSystem particlePrefab;
        public AudioConfig audioConfig;

        [Header("Color Tints")]
        [SerializeField] private Color redColor = new Color(1f, .24f, .28f);
        [SerializeField] private Color yellowColor = new Color(1f, .8f, .13f);
        [SerializeField] private Color greenColor = new Color(.2f, .83f, .4f);
        [SerializeField] private Color blueColor = new Color(.16f, .55f, 1f);

        private static GameCatalog _active;
        private void OnEnable() => _active = this;

        public Sprite Vehicle(VehicleKind kind, ColorID color, Facing facing, bool open)
        {
            return Vehicle(kind, color, facing, open, SaveData.GetEquippedSet(kind));
        }

        public Sprite Vehicle(VehicleKind kind, ColorID color, Facing facing, bool open, string setId)
        {
            if (!string.IsNullOrEmpty(setId) && setId != SaveData.DefaultVehicleSetId && skinSets != null)
            {
                var fromSet = FindSpriteInSet(skinSets, setId, kind, color, facing, open);
                if (fromSet != null) return fromSet;
            }

            return FindSprite(vehicles, kind, color, facing, open);
        }

        public Sprite GetSetPreviewSprite(VehicleKind kind, string setId, ColorID previewColor = ColorID.Red)
        {
            return Vehicle(kind, previewColor, Facing.Right, open: false, setId);
        }

        private static Sprite FindSpriteInSet(
            VehicleSkinSet[] sets,
            string setId,
            VehicleKind kind,
            ColorID color,
            Facing facing,
            bool open)
        {
            foreach (var set in sets)
            {
                if (set == null || set.kind != kind || !string.Equals(set.setId, setId, System.StringComparison.Ordinal))
                    continue;
                var sprite = FindSprite(set.art, kind, color, facing, open);
                if (sprite != null) return sprite;
            }
            return null;
        }

        private static Sprite FindSprite(VehicleArt[] list, VehicleKind kind, ColorID color, Facing facing, bool open)
        {
            if (list == null) return null;
            int dir = (int)facing;
            foreach (var art in list)
            {
                if (art == null || art.kind != kind || art.color != color) continue;
                var sprites = open ? art.seats : art.closed;
                if (sprites != null && dir >= 0 && dir < sprites.Length) return sprites[dir];
            }
            return null;
        }

        public Color GetTint(ColorID color) => color switch
        {
            ColorID.Red => redColor,
            ColorID.Yellow => yellowColor,
            ColorID.Green => greenColor,
            _ => blueColor
        };

        public static Color Tint(ColorID color)
        {
            if (_active != null) return _active.GetTint(color);
            return color switch
            {
                ColorID.Red => new Color(1f, .24f, .28f),
                ColorID.Yellow => new Color(1f, .8f, .13f),
                ColorID.Green => new Color(.2f, .83f, .4f),
                _ => new Color(.16f, .55f, 1f)
            };
        }
    }
}
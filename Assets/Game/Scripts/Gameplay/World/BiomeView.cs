using UnityEngine;
using UnityEngine.Rendering;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>Dresses the road and the light for the biome of the level, and lays out new road as the old wraps away.</summary>
    public class BiomeView : MonoBehaviour
    {
        [SerializeField, Tooltip("The road pieces, from the nearest to the farthest")]
        private MeshFilter[] tiles;
        [SerializeField] private MeshRenderer[] renderers;
        [SerializeField, Tooltip("The piece the car stands on at the start")]
        private int startTile = 2;
        [SerializeField, Tooltip("Pieces that go by before the road wraps")]
        private int tilesPerWrap = 2;

        private BiomeConfig _biome;
        private Ground _ground;
        private int _passed;

        [Inject]
        public void Construct(BiomeConfig biome, Ground ground)
        {
            _biome = biome;
            _ground = ground;
        }

        private void Start()
        {
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterials = _biome.materials;
            Light();
            Lay();
            _ground.Wrapped += OnWrapped;
        }

        private void OnDestroy()
        {
            if (_ground != null) _ground.Wrapped -= OnWrapped;
        }

        private void OnWrapped()
        {
            _passed += tilesPerWrap;
            Lay();
        }

        private void Lay()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                int piece = _passed + i - startTile;
                tiles[i].sharedMesh = _biome.tiles[Variant(piece, _biome.tiles.Length)];
            }
        }

        /// <summary>
        /// The look of a piece of the road: a calm start, then every look in turn, each round begun one look later.
        /// With three looks or more the same one never stands twice in a row.
        /// </summary>
        public static int Variant(int piece, int count)
        {
            if (piece <= 0 || count < 2) return 0;

            int looks = count - 1;
            int round = (piece - 1) / looks;
            return 1 + ((piece - 1) % looks + round) % looks;
        }

        private void Light()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = _biome.haze;
            RenderSettings.fogStartDistance = _biome.hazeStart;
            RenderSettings.fogEndDistance = _biome.hazeEnd;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = _biome.ambientSky;
            RenderSettings.ambientEquatorColor = _biome.ambientSide;
            RenderSettings.ambientGroundColor = _biome.ambientGround;

            var camera = Camera.main;
            if (camera != null) camera.backgroundColor = _biome.haze;

            foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;

                light.color = _biome.sun;
                light.intensity = _biome.sunPower;
                light.transform.rotation = Quaternion.Euler(_biome.sunAngles);
            }
        }
    }
}

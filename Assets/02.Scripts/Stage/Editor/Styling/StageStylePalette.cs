using UnityEngine;

namespace Team05.StageMap.Editor
{
    [CreateAssetMenu(menuName = "Team05/Stage Map/Color Theme", fileName = "ColorTheme")]
    public sealed class StageStylePalette : ScriptableObject
    {
        [SerializeField] private Color _tint = Color.white;
        [SerializeField, Range(0, 2)] private float _saturation = 1f;
        [SerializeField] private Color _shadowColor = new Color(0.55f, 0.55f, 0.55f);
        [SerializeField] private Color _lightColor = Color.white;
        [SerializeField] private Color _rimColor = Color.white;

        public void ApplyTo(Material material)
        {
            material.SetColor("_StyleTint", _tint);
            material.SetFloat("_StyleSaturation", _saturation);
            material.SetColor("_ShadowColor", _shadowColor);
            material.SetColor("_LightColor", _lightColor);
            material.SetColor("_RimColor", _rimColor);
        }

        public void ConfigureDefault(int index)
        {
            if (index == 0) // Forest
            {
                _shadowColor = new Color(0.39f, 0.50f, 0.58f);
                _lightColor = new Color(0.95f, 1, 0.86f);
                _rimColor = new Color(0.58f, 0.78f, 0.70f);
                _saturation = 0.9f;
            }
            else if (index == 1) // Swamp
            {
                _shadowColor = new Color(0.32f, 0.43f, 0.39f);
                _lightColor = new Color(0.85f, 0.9f, 0.73f);
                _rimColor = new Color(0.56f, 0.70f, 0.54f);
                _saturation = 0.8f;
            }
            else if (index == 2) // Graveyard
            {
                _shadowColor = new Color(0.38f, 0.4f, 0.5f);
                _lightColor = new Color(0.88f, 0.89f, 0.95f);
                _rimColor = new Color(0.68f, 0.68f, 0.82f);
                _saturation = 0.75f;
            }
            else // Dark fantasy
            {
                _shadowColor = new Color(0.33f, 0.40f, 0.52f);
                _lightColor = new Color(0.88f, 0.9f, 0.98f);
                _rimColor = new Color(0.58f, 0.67f, 0.8f);
                _saturation = 0.85f;
            }
        }
    }
}

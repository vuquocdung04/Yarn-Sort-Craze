using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace YarnSortCraze
{
    public class ItemDimmer
    {
        private static readonly int DimId = Shader.PropertyToID("_Dim");

        private readonly List<Renderer> plain = new();
        private readonly List<Renderer> styled = new();
        private readonly MaterialPropertyBlock block = new();
        private readonly TMP_Text[] labels;
        private readonly Color[] labelColors;

        public ItemDimmer(GameObject item)
        {
            foreach (Renderer renderer in item.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.sharedMaterial.HasProperty(DimId)) continue;

                if (renderer.HasPropertyBlock()) styled.Add(renderer);
                else plain.Add(renderer);
            }

            labels = item.GetComponentsInChildren<TMP_Text>(true);
            labelColors = new Color[labels.Length];
            for (int i = 0; i < labels.Length; i++) labelColors[i] = labels[i].color;
        }

        public void Set(float amount)
        {
            block.Clear();
            block.SetFloat(DimId, amount);
            foreach (Renderer renderer in plain) renderer.SetPropertyBlock(amount > 0f ? block : null);

            foreach (Renderer renderer in styled)
            {
                renderer.GetPropertyBlock(block);
                block.SetFloat(DimId, amount);
                renderer.SetPropertyBlock(block);
            }

            float light = Mathf.LinearToGammaSpace(1f - amount);
            for (int i = 0; i < labels.Length; i++) labels[i].color = labelColors[i] * new Color(light, light, light, 1f);
        }
    }
}

using UnityEngine;

public class EmissionPulse : MonoBehaviour
{
    [SerializeField] private Material targetMaterial;
    [SerializeField] private Color minColor = Color.black;
    [ColorUsage(false, true)] // Позволяет задавать HDR-значения яркости (например, R = 2)
    [SerializeField] private Color maxColor = new Color(2f, 0.36f, 0f, 1f);
    [SerializeField] private float cycleDuration = 2f; // Длительность полного цикла туда-обратно в секундах

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Update()
    {
        if (targetMaterial == null || cycleDuration <= 0f) return;

        // Плавный цикл от 0 до 1 и обратно к 0
        float t = Mathf.PingPong(Time.time * (2f / cycleDuration), 1f);

        // Используем SmoothStep для плавного затухания/разгорания (как в кривых анимации)
        t = Mathf.SmoothStep(0f, 1f, t);

        Color currentColor = Color.Lerp(minColor, maxColor, t);
        targetMaterial.SetColor(EmissionColorId, currentColor);
    }

    private void OnDestroy()
    {
        // Сбрасываем цвет материала при выходе из Play Mode в редакторе,
        // чтобы Git не помечал файл .mat как измененный каждый раз
        if (targetMaterial != null)
        {
            targetMaterial.SetColor(EmissionColorId, minColor);
        }
    }
}

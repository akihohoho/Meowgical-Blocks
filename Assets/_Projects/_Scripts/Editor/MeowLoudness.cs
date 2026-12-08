#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Đo độ to (RMS phần có tiếng) của các file tiếng mèo, để cân Volume từng tiếng trong FMOD.
// Menu: Tools > Meowgical > Measure Meow Loudness. Kết quả in ra Console.
public static class MeowLoudness
{
    [MenuItem("Tools/Meowgical/Measure Meow Loudness")]
    public static void Measure()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Projects/Audio/SFX/Cat" });
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();

            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0)) { Debug.LogWarning("Không đọc được " + path); continue; }

            int frame = Mathf.Max(1, clip.frequency / 50) * clip.channels;   // khung 20 ms
            int n = data.Length / frame;
            var rms = new float[n];
            float peak = 0f;
            for (int f = 0; f < n; f++)
            {
                double s = 0;
                for (int i = f * frame; i < (f + 1) * frame; i++) s += data[i] * data[i];
                rms[f] = Mathf.Sqrt((float)(s / frame));
                peak = Mathf.Max(peak, rms[f]);
            }

            // Chỉ tính các khung to hơn 1/5 khung to nhất (bỏ khoảng lặng)
            double e = 0; int c = 0;
            foreach (float v in rms) if (v > peak * 0.2f) { e += v * v; c++; }
            float loud = 20f * Mathf.Log10(Mathf.Sqrt((float)(e / Mathf.Max(1, c))) + 1e-9f);
            Debug.Log($"MEOW {System.IO.Path.GetFileName(path)}: {loud:F1} dB ({clip.length:F2}s)");
        }
    }
}
#endif

using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

// Sends one prompt to Google's Gemini API from the editor and hands back the reply text.
// The API key is kept in EditorPrefs on this computer only: never in the project, never in a build.
public static class MapAiGeminiClient
{
    public const string KEY_PAGE = "https://aistudio.google.com/apikey";
    private const string KEY_PREF = "AMothersOcean.MapAi.GeminiKey";
    private const string MODEL_PREF = "AMothersOcean.MapAi.GeminiModel";
    private const string DEFAULT_MODEL = "gemini-3.8-flash";
    private const string ENDPOINT = "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent";
    private const int TIMEOUT_SECONDS = 90;

    public static string ApiKey
    {
        get => EditorPrefs.GetString(KEY_PREF, string.Empty);
        set => EditorPrefs.SetString(KEY_PREF, value.Trim());
    }

    public static string Model
    {
        get => EditorPrefs.GetString(MODEL_PREF, DEFAULT_MODEL);
        set => EditorPrefs.SetString(MODEL_PREF, value.Trim());
    }

    public static bool HasKey => ApiKey.Length > 0;

    public static string MissingKeyMessage =>
        $"Cần khoá API Gemini. Bấm \"Lấy khoá\" để tạo ở {KEY_PAGE}, rồi dán vào ô Khoá API.";

    // json asks Gemini to answer with a JSON object only. The reply arrives on the main thread.
    public static void Send(string system, string prompt, bool json,
        Action<string> onReply, Action<string> onError)
    {
        UnityWebRequest request = new UnityWebRequest(string.Format(ENDPOINT, Model), UnityWebRequest.kHttpVerbPOST)
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(BuildBody(system, prompt, json))),
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = TIMEOUT_SECONDS
        };
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("x-goog-api-key", ApiKey);
        request.SendWebRequest();
        EditorApplication.CallbackFunction poll = null;
        poll = () =>
        {
            if (!request.isDone) return;
            EditorApplication.update -= poll;
            Finish(request, onReply, onError);
        };
        EditorApplication.update += poll;
    }

    private static string BuildBody(string system, string prompt, bool json)
    {
        MapAiGeminiRequest body = new MapAiGeminiRequest
        {
            systemInstruction = MapAiGeminiContent.Of(system),
            contents = new[] { MapAiGeminiContent.Of(prompt) },
            generationConfig = new MapAiGeminiConfig { responseMimeType = json ? "application/json" : "text/plain" }
        };
        return JsonUtility.ToJson(body);
    }

    private static void Finish(UnityWebRequest request, Action<string> onReply, Action<string> onError)
    {
        string body = request.downloadHandler.text;
        long code = request.responseCode;
        bool success = request.result == UnityWebRequest.Result.Success;
        bool offline = request.result == UnityWebRequest.Result.ConnectionError;
        request.Dispose();
        // Gemini answers with JSON both on success and on failure; a dropped connection has no body.
        MapAiGeminiResponse response = body.Length > 0
            ? JsonUtility.FromJson<MapAiGeminiResponse>(body) : new MapAiGeminiResponse();
        if (!success)
        {
            // The Console keeps the full answer, with the time, for checking repeated failures.
            Debug.LogWarning($"Gemini ({Model}) lỗi {code}: {response.error.message}");
            onError(offline ? "Không kết nối được tới Gemini. Kiểm tra Internet rồi thử lại."
                : DescribeError(code, response.error));
            return;
        }
        string text = response.Text();
        if (text.Length == 0) onError("Gemini không trả lời nội dung nào. Hãy thử lại hoặc viết yêu cầu khác.");
        else onReply(text);
    }

    // Plain words for the failures a user can do something about, the key ones first.
    private static string DescribeError(long code, MapAiGeminiError error)
    {
        bool badKey = error.message.IndexOf("API key", StringComparison.OrdinalIgnoreCase) >= 0;
        if (code == 400 && badKey || code == 401 || code == 403)
            return $"Khoá API Gemini không dùng được (sai, hết hạn hoặc bị khoá). Hãy tạo khoá mới ở {KEY_PAGE}.";
        if (code == 404) return $"Gemini không có model \"{Model}\". Hãy sửa tên model.";
        if (code == 429) return "Đã hết lượt miễn phí của Gemini lúc này. Đợi vài phút (hoặc tới ngày mai) rồi thử lại.";
        if (code >= 500)
            return $"Máy chủ Gemini đang bận hoặc lỗi ({code}: {error.message}). Thử lại sau ít phút.";
        return $"Gemini báo lỗi {code}: {error.message}";
    }
}

// The JSON shapes of a generateContent request and reply. Field names must match the API.
[Serializable]
public sealed class MapAiGeminiPart
{
    public string text = string.Empty;
}

[Serializable]
public sealed class MapAiGeminiContent
{
    public MapAiGeminiPart[] parts = new MapAiGeminiPart[0];

    public static MapAiGeminiContent Of(string text)
    {
        return new MapAiGeminiContent { parts = new[] { new MapAiGeminiPart { text = text } } };
    }
}

[Serializable]
public sealed class MapAiGeminiConfig
{
    public string responseMimeType = "text/plain";
}

[Serializable]
public sealed class MapAiGeminiRequest
{
    public MapAiGeminiContent systemInstruction = new MapAiGeminiContent();
    public MapAiGeminiContent[] contents = new MapAiGeminiContent[0];
    public MapAiGeminiConfig generationConfig = new MapAiGeminiConfig();
}

[Serializable]
public sealed class MapAiGeminiCandidate
{
    public MapAiGeminiContent content = new MapAiGeminiContent();
}

[Serializable]
public sealed class MapAiGeminiError
{
    public int code;
    public string message = string.Empty;
}

[Serializable]
public sealed class MapAiGeminiResponse
{
    public MapAiGeminiCandidate[] candidates = new MapAiGeminiCandidate[0];
    public MapAiGeminiError error = new MapAiGeminiError();

    // The first answer's text; empty when Gemini blocked or returned nothing.
    public string Text()
    {
        if (candidates.Length == 0) return string.Empty;
        StringBuilder text = new StringBuilder();
        foreach (MapAiGeminiPart part in candidates[0].content.parts) text.Append(part.text);
        return text.ToString().Trim();
    }
}

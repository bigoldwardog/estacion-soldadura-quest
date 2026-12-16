using System.IO;
using System.Xml;
using UnityEditor.Android;

public sealed class QuestManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000;
    private const string Android = "http://schemas.android.com/apk/res/android";

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src/main/AndroidManifest.xml");
        var doc = new XmlDocument();
        doc.Load(file);
        var manifest = doc.DocumentElement;
        foreach (string permission in new[]
        {
            "com.oculus.permission.USE_SCENE",
            "com.oculus.permission.USE_ANCHOR_API"
        })
        {
            XmlElement item = null;
            foreach (XmlElement existing in manifest.SelectNodes("uses-permission"))
                if (existing.GetAttribute("name", Android) == permission) item = existing;
            if (item == null)
            {
                item = doc.CreateElement("uses-permission");
                item.SetAttribute("name", Android, permission);
                manifest.AppendChild(item);
            }
        }
        XmlElement feature = null;
        foreach (XmlElement existing in manifest.SelectNodes("uses-feature"))
            if (existing.GetAttribute("name", Android) == "com.oculus.feature.PASSTHROUGH") feature = existing;
        if (feature == null)
        {
            feature = doc.CreateElement("uses-feature");
            feature.SetAttribute("name", Android, "com.oculus.feature.PASSTHROUGH");
            manifest.AppendChild(feature);
        }
        feature.SetAttribute("required", Android, "true");
        doc.Save(file);
    }
}

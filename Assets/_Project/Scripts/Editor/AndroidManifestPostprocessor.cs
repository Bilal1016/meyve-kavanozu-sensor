using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace MeyveKavanozu.EditorTools
{
    // Haptics JNI ile Vibrator kullanıyor. Unity VIBRATE iznini yalnızca kodda Handheld.Vibrate
    // görürse ekler; bu yüzden üretilen Gradle projesinin manifest'ine izni biz ekleriz.
    // (İzin olmazsa vibrate() çağrısı SecurityException fırlatır.)
    class AndroidManifestPostprocessor : IPostGenerateGradleAndroidProject
    {
        const string AndroidNs = "http://schemas.android.com/apk/res/android";
        const string Permission = "android.permission.VIBRATE";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // path = unityLibrary modülü
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning($"[Manifest] Bulunamadı: {manifestPath}");
                return;
            }

            var doc = new XmlDocument();
            doc.Load(manifestPath);
            var manifest = doc.DocumentElement;

            foreach (XmlNode n in manifest.SelectNodes("uses-permission"))
                if (n.Attributes?["android:name"]?.Value == Permission) return; // zaten var

            var el = doc.CreateElement("uses-permission");
            el.SetAttribute("name", AndroidNs, Permission);
            manifest.PrependChild(el);
            doc.Save(manifestPath);
            Debug.Log($"[Manifest] {Permission} eklendi.");
        }
    }
}

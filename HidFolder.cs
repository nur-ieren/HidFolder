// Assets/nur_ieren/HidFolder/HidFolder.cs
// Editor外のフォルダでもビルドが壊れないよう #if UNITY_EDITOR で囲んでいる。
#if UNITY_EDITOR
// Unity 6000.0.67f1 想定。Projectウィンドウのツリー表示から、指定フォルダを「見た目だけ」消す。
// 実ファイル・.meta・GUIDには一切触らない。設定は UserSettings/ に保存（Git管理外）。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

// CS0101(同名クラスとの衝突)予防のため、nur_ieren 名前空間に置く。
// 旧版(グローバル名前空間)から差し替えた場合、EditorWindow のレイアウト保持
// (開いているウィンドウの位置等)は初期化される可能性がある。
namespace nur_ieren
{
[InitializeOnLoad]
public static class HidFolder
{
    const string SavePath = "UserSettings/HiddenProjectFolders.txt";
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static |
                             BindingFlags.Public | BindingFlags.NonPublic;

    static readonly HashSet<string> hiddenGuids = new HashSet<string>();
    static List<string> hiddenPaths = new List<string>();
    static readonly Dictionary<int, string> pathCache = new Dictionary<int, string>();

    static readonly Type BrowserType =
        typeof(Editor).Assembly.GetType("UnityEditor.ProjectBrowser");

    // ツリーごと（ブラウザ+フィールド名）の直前のスクロール位置と行数
    static readonly Dictionary<string, Vector2> lastScroll = new Dictionary<string, Vector2>();
    static readonly Dictionary<string, int> lastCount = new Dictionary<string, int>();

    static double lastRun;
    // 警告は種類ごとに1回だけ出す(全体で1回にすると後続の別種警告が出なくなるため)
    static readonly HashSet<string> warnedKinds = new HashSet<string>();

    // ---------- 言語 ----------
    const string LangKey = "nur_ieren.HidFolder.Language"; // "ja" or "en"（HidFolder専用の設定）

    public static bool IsJapanese => EditorPrefs.GetString(LangKey, "ja") == "ja";
    public static string T(string ja, string en) => IsJapanese ? ja : en;
    public static void SetLanguage(bool japanese) => EditorPrefs.SetString(LangKey, japanese ? "ja" : "en");

    static HidFolder()
    {
        if (BrowserType == null)
            Warn("browser-not-found", T("ProjectBrowser が見つかりません。Unityのバージョンが想定と違う可能性があります。",
                   "ProjectBrowser not found. The Unity version may differ from what is expected."));
        Load();
        RebuildPaths();
        EditorApplication.update += OnUpdate;
        EditorApplication.projectChanged += () => { pathCache.Clear(); RebuildPaths(); };
    }

    // ---------- メニュー ----------

    // Validate は実行側と同名でないと紐づかない（旧: "Assets/Show Folder" は不一致で無効だった）
    [MenuItem("Assets/Hide Folder", true)]
    static bool ToggleValidate()
    {
        var folders = Selection.assetGUIDs
            .Where(g => AssetDatabase.IsValidFolder(AssetDatabase.GUIDToAssetPath(g)))
            .ToArray();
        if (folders.Length == 0) return false;
        // 選択フォルダが全て非表示中ならチェックを付け、トグルの向きが分かるようにする
        Menu.SetChecked("Assets/Hide Folder", folders.All(g => hiddenGuids.Contains(g)));
        return true;
    }

    [MenuItem("Assets/Hide Folder", false, 1900)]
    static void Toggle()
    {
        var folders = Selection.assetGUIDs
            .Where(g => AssetDatabase.IsValidFolder(AssetDatabase.GUIDToAssetPath(g)))
            .ToArray();
        if (folders.Length == 0) return;

        // 混在選択でも結果が予測できるよう、個別反転ではなく「全て隠す／全て表示」に寄せる
        bool hide = folders.Any(g => !hiddenGuids.Contains(g));
        foreach (var guid in folders)
        {
            if (hide) hiddenGuids.Add(guid);
            else hiddenGuids.Remove(guid);
        }

        // 隠したフォルダが選択されたまま残ると見えない選択になるので外す
        if (hide)
            Selection.objects = Selection.objects
                .Where(o => !hiddenGuids.Contains(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(o))))
                .ToArray();

        Changed();
    }

    public static IReadOnlyCollection<string> HiddenGuids => hiddenGuids;

    public static void Show(string guid) { hiddenGuids.Remove(guid); Changed(); }
    public static void ShowAll() { hiddenGuids.Clear(); Changed(); }

    static void Changed()
    {
        Save();
        RebuildPaths();
        // 隠す→表示に戻す時はツリーを作り直す必要があるので、全ブラウザを再読込
        foreach (var b in GetBrowsers())
        {
            foreach (var tree in GetTrees(b))
                ReloadTree(tree.Value);
            b.Repaint();
        }
        EditorApplication.RepaintProjectWindow();
    }

    // ---------- 永続化 ----------

    static void Load()
    {
        // 静的コンストラクタから呼ばれるので、ここで例外を出すと型初期化ごと失敗する
        try
        {
            hiddenGuids.Clear();
            if (!File.Exists(SavePath)) return;
            foreach (var line in File.ReadAllLines(SavePath))
                if (!string.IsNullOrWhiteSpace(line)) hiddenGuids.Add(line.Trim());
        }
        catch (Exception e)
        {
            Debug.LogWarning("[HidFolder] Load failed: " + e.Message);
        }
    }

    static void Save()
    {
        try
        {
            Directory.CreateDirectory("UserSettings");
            File.WriteAllLines(SavePath, hiddenGuids);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[HidFolder] Save failed: " + e.Message);
        }
    }

    static void RebuildPaths()
    {
        // 静的コンストラクタからも呼ばれるので、ここで例外を出すと型初期化ごと失敗する
        try
        {
            // GUID保存なので、フォルダをリネーム・移動しても追従する
            hiddenPaths = hiddenGuids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !string.IsNullOrEmpty(p))
                .ToList();
        }
        catch (Exception e)
        {
            Warn("rebuild-paths-failed", T("非表示フォルダのパス再構築に失敗: ", "Failed to rebuild hidden folder paths: ") + e.Message);
        }
    }

    // ---------- リフレクションで行を間引く ----------

    static IEnumerable<EditorWindow> GetBrowsers()
    {
        if (BrowserType == null) yield break;
        foreach (var o in Resources.FindObjectsOfTypeAll(BrowserType))
            if (o is EditorWindow w) yield return w;
    }

    static FieldInfo FindField(Type t, string name)
    {
        while (t != null)
        {
            var f = t.GetField(name, All | BindingFlags.DeclaredOnly);
            if (f != null) return f;
            t = t.BaseType;
        }
        return null;
    }

    static bool IsHidden(int instanceId)
    {
        if (!pathCache.TryGetValue(instanceId, out var path))
            pathCache[instanceId] = path = AssetDatabase.GetAssetPath(instanceId);
        if (string.IsNullOrEmpty(path)) return false;
        foreach (var h in hiddenPaths)
            if (path == h || path.StartsWith(h + "/", StringComparison.Ordinal)) return true;
        return false;
    }

    static void OnUpdate()
    {
        if (hiddenPaths.Count == 0) return;
        if (EditorApplication.timeSinceStartup - lastRun < 0.05) return;
        lastRun = EditorApplication.timeSinceStartup;

        foreach (var browser in GetBrowsers())
        {
            bool removed = false;
            foreach (var tree in GetTrees(browser))
                removed |= FilterTree(browser, tree.Key, tree.Value);
            if (removed) browser.Repaint();
        }
    }

    // ProjectBrowser 内のツリー（アセットツリー／フォルダツリー）を探す。
    // Unity のバージョンでフィールド名が変わっても拾えるよう、候補名と型の特徴の両方で探す。
    static IEnumerable<KeyValuePair<string, object>> GetTrees(EditorWindow browser)
    {
        var found = new List<KeyValuePair<string, object>>();
        var seen = new HashSet<object>();

        foreach (var name in new[] { "m_AssetTree", "m_FolderTree", "m_TreeView", "m_AssetTreeView", "m_FolderTreeView" })
        {
            object tree = null;
            try { tree = FindField(browser.GetType(), name)?.GetValue(browser); }
            catch (Exception e)
            {
                Warn("field-read-failed", T("ツリーの取得に失敗: ", "Failed to read a tree field: ") + e.Message);
            }
            if (tree != null && seen.Add(tree))
                found.Add(new KeyValuePair<string, object>(name, tree));
        }

        // 候補名で一部だけ見つかった場合も、残りを補えるよう常に予備探索を行う:
        // data プロパティと state を持つフィールドを探す
        for (var t = browser.GetType(); t != null; t = t.BaseType)
        {
            foreach (var f in t.GetFields(All | BindingFlags.DeclaredOnly))
            {
                object value;
                try { value = f.GetValue(browser); } catch { continue; }
                if (value == null || !seen.Add(value)) continue;
                var vt = value.GetType();
                if (vt.GetProperty("data", All) != null && GetTreeState(value) != null)
                    found.Add(new KeyValuePair<string, object>(f.Name, value));
            }
        }

        if (found.Count == 0)
            Warn("trees-not-found", T("Projectウィンドウのツリーが見つかりません。内部構造が想定と違います。", "Project window trees not found. The internal structure differs from what is expected."));

        return found;
    }

    static object GetDataSource(object tree)
    {
        foreach (var name in new[] { "data", "Data", "dataSource", "DataSource" })
        {
            var ds = tree.GetType().GetProperty(name, All)?.GetValue(tree);
            if (ds != null) return ds;
        }
        return null;
    }

    static IList<TreeViewItem> GetRows(object ds)
    {
        foreach (var name in new[] { "m_Rows", "m_rows", "Rows", "rows" })
        {
            if (FindField(ds.GetType(), name)?.GetValue(ds) is IList<TreeViewItem> rows)
                return rows;
            if (ds.GetType().GetProperty(name, All)?.GetValue(ds) is IList<TreeViewItem> propRows)
                return propRows;
        }

        var getRows = ds.GetType().GetMethod("GetRows", All, null, Type.EmptyTypes, null);
        if (getRows?.Invoke(ds, null) is IList<TreeViewItem> methodRows)
            return methodRows;

        return null;
    }

    static TreeViewState GetTreeState(object tree)
    {
        foreach (var name in new[] { "state", "State" })
        {
            if (tree.GetType().GetProperty(name, All)?.GetValue(tree) is TreeViewState state)
                return state;
        }
        foreach (var name in new[] { "m_State", "m_TreeViewState", "state" })
        {
            if (FindField(tree.GetType(), name)?.GetValue(tree) is TreeViewState state)
                return state;
        }
        return null;
    }

    static void ReloadTree(object tree)
    {
        if (tree == null) return;
        try
        {
            var reload = tree.GetType().GetMethod("ReloadData", All, null, Type.EmptyTypes, null)
                         ?? tree.GetType().GetMethod("Reload", All, null, Type.EmptyTypes, null);
            if (reload != null)
            {
                reload.Invoke(tree, null);
                return;
            }

            var ds = GetDataSource(tree);
            ds?.GetType().GetMethod("ReloadData", All, null, Type.EmptyTypes, null)?.Invoke(ds, null);
        }
        catch (Exception e)
        {
            Warn("reload-failed", T("ツリーの再読込に失敗: ", "Failed to reload a tree: ") + e.Message);
        }
    }

    static bool FilterTree(EditorWindow browser, string fieldName, object tree)
    {
        try
        {
            if (tree == null) return false;

            // TreeViewController.data -> ITreeViewDataSource
            var ds = GetDataSource(tree);
            if (ds == null) return false;

            var rows = GetRows(ds);
            if (rows == null)
            {
                Warn("rows-not-found", T("ツリーの行データが見つかりません。内部構造が想定と違います。", "Tree rows not found. The internal structure differs from what is expected."));
                return false;
            }

            bool removed = false;
            for (int i = rows.Count - 1; i >= 0; i--)
            {
                if (IsHidden(rows[i].id)) { rows.RemoveAt(i); removed = true; }
            }

            // 行の再構築でスクロールが先頭に戻されるのを防ぐ。
            // 直前まで下にいたのに、行を間引いたタイミングで先頭に飛んでいたら元に戻す。
            // 開いたフォルダに隠し対象が含まれない場合は removed が false になるので、
            // 「行数が変わった（=展開/折りたたみで再構築された）」ことも条件に含める。
            var state = GetTreeState(tree);
            if (state != null)
            {
                string key = browser.GetInstanceID() + fieldName;
                int count = rows.Count;
                bool rowsChanged = removed ||
                                   (lastCount.TryGetValue(key, out var prevCount) && prevCount != count);
                lastCount[key] = count;

                if (rowsChanged && state.scrollPos.y < 1f &&
                    lastScroll.TryGetValue(key, out var prev) && prev.y > 1f)
                    state.scrollPos = prev;
                else
                    lastScroll[key] = state.scrollPos;
            }
            return removed;
        }
        catch (Exception e)
        {
            Warn("reflection-failed", T("リフレクションに失敗: ", "Reflection failed: ") + e.Message);
            return false;
        }
    }

    static void Warn(string kind, string msg)
    {
        if (!warnedKinds.Add(kind)) return;
        Debug.LogWarning("[HidFolder] " + msg);
    }
}

// 隠したフォルダの一覧・復帰用ウィンドウ（ツリーから消えるので復帰口が必要）
public class HiddenFoldersWindow : EditorWindow
{
    Vector2 scroll;

    [MenuItem("nur_ieren/HidFolder/Hidden Folders", false, 1070)]
    static void Open() => GetWindow<HiddenFoldersWindow>(HidFolder.T("隠しフォルダ", "Hidden Folders"));

    void OnGUI()
    {
        titleContent = new GUIContent(HidFolder.T("隠しフォルダ", "Hidden Folders"));

        using (new EditorGUILayout.HorizontalScope())
        {
            // 左: すべて表示
            if (GUILayout.Button(HidFolder.T("すべて表示", "Show All"), GUILayout.Width(100)))
                HidFolder.ShowAll();

            GUILayout.FlexibleSpace();

            // 右: 言語切り替え（EN / JP）
            int current = HidFolder.IsJapanese ? 1 : 0;
            int selected = GUILayout.Toolbar(current, new[] { "EN", "JP" }, GUILayout.Width(80));
            if (selected != current) HidFolder.SetLanguage(selected == 1);
        }

        var guids = HidFolder.HiddenGuids.ToList();
        if (guids.Count == 0)
            EditorGUILayout.HelpBox(HidFolder.T("隠しているフォルダはありません。", "No hidden folders."), MessageType.Info);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(string.IsNullOrEmpty(path)
                    ? HidFolder.T("(見つかりません) ", "(missing) ") + guid
                    : path);
                if (GUILayout.Button(HidFolder.T("表示", "Show"), GUILayout.Width(50))) HidFolder.Show(guid);
            }
        }
        EditorGUILayout.EndScrollView();
    }

    void OnInspectorUpdate() => Repaint();
}
}
#endif
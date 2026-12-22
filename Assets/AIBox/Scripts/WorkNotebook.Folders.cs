using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Notebook file explorer (like the one in aluOS): path, Back, folders in a grid and files in a list.
    /// One click selects, two clicks open. Files open in the Notepad. The nao_abrir folder asks for a password.
    /// The data lives in FileSystem.
    /// </summary>
    public partial class WorkNotebook
    {
        const float FoldersWidth = 720f, FoldersHeight = 420f;

        FileSystem system;
        OSNode currentFolder, selectedItem;
        Text foldersPath, notesText, passwordNotice;
        Button backButton, openItemButton, deleteItemButton;
        RectTransform foldersContent, passwordPanel;
        ScrollRect foldersScroll, notesScroll;
        InputField passwordField;
        readonly Dictionary<OSNode, Image> itemBackgrounds = new Dictionary<OSNode, Image>();
        readonly Dictionary<string, Image> sidebarBackgrounds = new Dictionary<string, Image>();

        // =====================================================================
        // Building
        // =====================================================================
        void BuildFoldersWindow()
        {
            system = new FileSystem();
            NewWindow(App.Folders, "Pastas", FoldersWidth, FoldersHeight, 1f, out var c);

            // toolbar
            var bar = UIKit.AddPanel(c, "Toolbar", AeroTheme.Selection);
            UIKit.PlaceAt(bar, 0f, 0f, FoldersWidth, 36f);
            backButton = AeroTheme.AddButton(bar, font, "< Voltar", GoBack, 13);
            UIKit.PlaceAt((RectTransform)backButton.transform, 8f, 6f, 84f, 24f);
            var box = UIKit.AddPanel(bar, "Path", Color.white);
            UIKit.PlaceAt(box, 100f, 6f, 410f, 24f);
            foldersPath = UIKit.AddText(box, font, "", 13, AeroTheme.Ink, TextAnchor.MiddleLeft);
            UIKit.Anchor(foldersPath.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            openItemButton = AeroTheme.AddButton(bar, font, "Abrir", () => OpenItem(selectedItem), 13);
            UIKit.PlaceAt((RectTransform)openItemButton.transform, 520f, 6f, 90f, 24f);
            deleteItemButton = AeroTheme.AddButton(bar, font, "Excluir", DeleteSelected, 13);
            UIKit.PlaceAt((RectTransform)deleteItemButton.transform, 618f, 6f, 94f, 24f);

            // sidebar: the folders of /home/voce
            var sidebar = UIKit.AddPanel(c, "Sidebar", sidebarColor);
            UIKit.PlaceAt(sidebar, 0f, 36f, 150f, FoldersHeight - 36f);
            sidebarBackgrounds.Clear();
            var start = UIKit.AddButton(sidebar, font, "voce", () => JumpTo(system.Root), sidebarColor, AeroTheme.Ink, 14);
            UIKit.PlaceAt((RectTransform)start.transform, 4f, 6f, 142f, 28f);
            PrepareSidebarButton(start, "", true);
            for (int i = 0; i < system.Root.children.Count; i++)
            {
                var node = system.Root.children[i];
                var b = UIKit.AddButton(sidebar, font, node.name, () => JumpTo(node), sidebarColor, AeroTheme.Ink, 14);
                UIKit.PlaceAt((RectTransform)b.transform, 4f, 40f + i * 32f, 142f, 28f);
                PrepareSidebarButton(b, node.name, false);
            }

            // main area
            foldersScroll = UIKit.AddScroll(c, Color.white, out foldersContent, 4);
            UIKit.PlaceAt((RectTransform)foldersScroll.transform, 150f, 36f, FoldersWidth - 150f, FoldersHeight - 36f);

            // password (on top of the main area)
            passwordPanel = UIKit.AddPanel(c, "Password", Color.white);
            UIKit.PlaceAt(passwordPanel, 150f, 36f, FoldersWidth - 150f, FoldersHeight - 36f);
            var padlock = UIKit.AddText(passwordPanel, font, "<b>Pasta protegida</b>\n\nSenha de 4 dígitos\n<color=#5c7480>dica: \"" + FileScript.DoNotOpenHint + "\"</color>", 16, AeroTheme.Ink, TextAnchor.UpperCenter);
            UIKit.PlaceAt(padlock.rectTransform, 20f, 60f, FoldersWidth - 190f, 110f);
            passwordField = UIKit.AddField(passwordPanel, font, "0000", false, 18, UIKit.Hex("f3f8fa"), AeroTheme.Ink, AeroTheme.Faded, AeroTheme.Ink);
            UIKit.PlaceAt((RectTransform)passwordField.transform, (FoldersWidth - 150f) * 0.5f - 70f, 180f, 140f, 34f);
            passwordField.characterLimit = 4;
            passwordField.contentType = InputField.ContentType.IntegerNumber;
            passwordField.onSubmit.AddListener(_ => TryPassword());
            var enter = AeroTheme.AddButton(passwordPanel, font, "Destrancar", TryPassword, 14);
            UIKit.PlaceAt((RectTransform)enter.transform, (FoldersWidth - 150f) * 0.5f - 70f, 224f, 140f, 28f);
            passwordNotice = UIKit.AddText(passwordPanel, font, "", 14, AeroTheme.Alert, TextAnchor.UpperCenter);
            UIKit.PlaceAt(passwordNotice.rectTransform, 20f, 264f, FoldersWidth - 190f, 24f);
            passwordPanel.gameObject.SetActive(false);

            BuildNotepad();
            JumpTo(system.Root);
        }

        /// <summary>Sidebar button: left aligned and with an empty text in front (the automated test does not mistake it for others).</summary>
        void PrepareSidebarButton(Button b, string key, bool start)
        {
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            UIKit.Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 0), new Vector2(-4, 0));
            var empty = UIKit.AddText((RectTransform)b.transform, font, "", 1, Color.clear, TextAnchor.MiddleCenter);
            empty.transform.SetAsFirstSibling();
            var ic = UIKit.AddPicture((RectTransform)b.transform, "Icon", PixelIcon.GetTexture(start ? "folder" : key == "nao_abrir" ? "folder_gray" : "folder"));
            UIKit.PlaceAt(ic.rectTransform, 6f, 6f, 16f, 16f);
            sidebarBackgrounds[key] = b.GetComponent<Image>();
        }

        void BuildNotepad()
        {
            var j = NewWindow(App.None, "Bloco de notas", 560f, 380f, 1f, out var c);
            windowManager.Rename(App.None.ToString(), "Notas");
            notesScroll = UIKit.AddScroll(c, Color.white, out var content, 0);
            UIKit.PlaceAt((RectTransform)notesScroll.transform, 0f, 0f, 560f, 380f);
            notesText = UIKit.AddLine(content, longFont, "", 15, AeroTheme.Ink);
        }

        // =====================================================================
        // Navigating
        // =====================================================================

        /// <summary>Opens the explorer in a root folder (desktop icon, Start menu).</summary>
        void OpenFolder(string name)
        {
            OpenApp(App.Folders, false);
            JumpTo(system.Root.Child(name) ?? system.Root);
        }

        /// <summary>For the automated test: opens a path relative to /home/voce (folder or file).</summary>
        public void OpenPath(string path)
        {
            var node = system?.Find(path);
            if (node == null) return;
            OpenApp(App.Folders, false);
            if (node.folder) JumpTo(node);
            else { JumpTo(node.parent); OpenItem(node); }
        }

        void JumpTo(OSNode folder)
        {
            if (folder == null) return;
            currentFolder = folder;
            selectedItem = null;
            foldersPath.text = folder.Path;
            backButton.interactable = folder.parent != null;
            string key = folder.parent == null ? "" : folder.parent == system.Root ? folder.name : null;
            foreach (var kv in sidebarBackgrounds) kv.Value.color = kv.Key == key ? mainColor : sidebarColor;
            bool locked = folder.Locked;
            passwordPanel.gameObject.SetActive(locked);
            if (locked)
            {
                passwordField.text = "";
                passwordNotice.text = "";
            }
            DrawItems();
            RefreshItemButtons();
        }

        void GoBack() { if (currentFolder?.parent != null) JumpTo(currentFolder.parent); }

        void TryPassword()
        {
            if (system.Unlock(currentFolder, passwordField.text)) JumpTo(currentFolder);
            else
            {
                passwordNotice.text = "Senha errada.";
                passwordField.text = "";
            }
        }

        /// <summary>Folders in a grid (big icons) and, below, the files in a list with their size.</summary>
        void DrawItems()
        {
            UIKit.ClearChildren(foldersContent);
            itemBackgrounds.Clear();
            if (currentFolder.Locked) return;
            var folders = new List<OSNode>();
            var files = new List<OSNode>();
            foreach (var f in currentFolder.children) (f.folder ? folders : files).Add(f);

            if (folders.Count > 0)
            {
                const float cell = 92f;
                int perRow = Mathf.Max(1, Mathf.FloorToInt((FoldersWidth - 150f - 16f) / cell));
                int lines = (folders.Count + perRow - 1) / perRow;
                var grid = new GameObject("Grid", typeof(RectTransform), typeof(LayoutElement));
                var g = (RectTransform)grid.transform;
                g.SetParent(foldersContent, false);
                grid.layer = foldersContent.gameObject.layer;
                grid.GetComponent<LayoutElement>().preferredHeight = lines * 86f + 8f;
                for (int i = 0; i < folders.Count; i++)
                {
                    var node = folders[i];
                    var item = UIKit.AddPanel(g, "Folder_" + node.name, new Color(1f, 1f, 1f, 0f));
                    UIKit.PlaceAt(item, 8f + (i % perRow) * cell, 8f + (i / perRow) * 86f, cell - 6f, 80f);
                    var ic = UIKit.AddPicture(item, "Icon", PixelIcon.GetTexture(node.password != null || node.name == "nao_abrir" ? "folder_gray" : "folder"));
                    UIKit.PlaceAt(ic.rectTransform, (cell - 6f - 32f) * 0.5f, 4f, 32f, 32f);
                    var t = UIKit.AddText(item, font, node.name, 13, AeroTheme.Ink, TextAnchor.UpperCenter);
                    UIKit.PlaceAt(t.rectTransform, 0f, 40f, cell - 6f, 36f);
                    Interaction(item, node);
                }
            }

            foreach (var node in files)
            {
                var line = UIKit.AddPanel(foldersContent, "File_" + node.name, new Color(1f, 1f, 1f, 0f));
                line.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
                var ic = UIKit.AddPicture(line, "Icon", PixelIcon.GetTexture(FileIcon(node)));
                UIKit.PlaceAt(ic.rectTransform, 10f, 6f, 16f, 16f);
                var t = UIKit.AddText(line, font, node.name, 14, AeroTheme.Ink, TextAnchor.MiddleLeft);
                UIKit.Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(34, 0), new Vector2(-110, 0));
                var size = UIKit.AddText(line, font, node.Size, 13, AeroTheme.Faded, TextAnchor.MiddleRight);
                UIKit.Anchor(size.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-104, 0), new Vector2(-10, 0));
                Interaction(line, node);
            }

            if (folders.Count == 0 && files.Count == 0)
                UIKit.AddLine(foldersContent, font, "<color=#5c7480>Esta pasta está vazia.</color>", 14, AeroTheme.Ink);
            Canvas.ForceUpdateCanvases();
            foldersScroll.verticalNormalizedPosition = 1f;
        }

        static string FileIcon(OSNode node) => node.Extension switch
        {
            "png" => "photo",
            "pdf" or "ods" => "cert",
            "js" => "peep",
            _ => "notes",
        };

        void Interaction(RectTransform target, OSNode node)
        {
            itemBackgrounds[node] = target.GetComponent<Image>();
            var a = target.gameObject.AddComponent<OSDrag>();
            a.canDrag = () => false; // click only: dragging is left to the scroll
            a.onRing = () => SelectItem(node);
            a.onDoubleClick = () => OpenItem(node);
        }

        void SelectItem(OSNode node)
        {
            selectedItem = node;
            foreach (var kv in itemBackgrounds) kv.Value.color = kv.Key == node ? new Color(0.84f, 0.94f, 0.97f, 1f) : new Color(1f, 1f, 1f, 0f);
            RefreshItemButtons();
        }

        void RefreshItemButtons()
        {
            openItemButton.interactable = selectedItem != null;
            deleteItemButton.interactable = selectedItem != null;
        }

        void OpenItem(OSNode node)
        {
            if (node == null) return;
            if (node.folder) { JumpTo(node); return; }
            if (node.Extension == "js") { OpenInPeep(node); return; }
            var notes = windowManager.Window("Notas");
            notes.SetTitle(node.name + "  ·  Bloco de notas");
            notesText.text = node.text != null
                ? UIKit.Readable(node.text)
                : node.Extension == "png"
                    ? "<color=#5c7480>[imagem]  " + node.name + "\n\nA prévia não carregou: o arquivo foi copiado de um disco antigo e está pela metade.</color>"
                    : "<color=#5c7480>[documento]  " + node.name + "\n\nPrévia indisponível no notebook da empresa.\nPolítica de segurança da Vértice, item 4.2.</color>";
            windowManager.Open("Notas");
            Canvas.ForceUpdateCanvases();
            notesScroll.verticalNormalizedPosition = 1f;
        }

        void DeleteSelected()
        {
            if (selectedItem == null) return;
            system.ToTrash(selectedItem);
            JumpTo(currentFolder);
            RefreshTrash();
        }

        /// <summary>Restores an explorer item that was in the Trash (called by the Trash window).</summary>
        void RestoreFile(OSNode node)
        {
            system.Restore(node);
            if (currentFolder != null) JumpTo(currentFolder);
            RefreshTrash();
        }
    }
}

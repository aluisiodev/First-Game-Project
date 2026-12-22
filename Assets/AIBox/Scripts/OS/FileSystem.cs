using System.Collections.Generic;

namespace AIBox
{
    /// <summary>A folder or a file of the notebook.</summary>
    public class OSNode
    {
        public string name, text, password;
        public bool folder;
        public OSNode parent;
        public readonly List<OSNode> children = new List<OSNode>();
        /// <summary>Folder with a password, not opened yet.</summary>
        public bool Locked => folder && password != null;

        public string Extension
        {
            get { int i = name.LastIndexOf('.'); return i < 0 ? "" : name.Substring(i + 1).ToLowerInvariant(); }
        }
        public bool Text => Extension == "txt" || Extension == "csv" || Extension == "json" || Extension == "md";

        public string Path => parent == null ? "/home/voce" : parent.Path + "/" + name;

        /// <summary>Stable size (the same in every playthrough), from the name and the content.</summary>
        public string Size
        {
            get
            {
                if (folder) return children.Count + (children.Count == 1 ? " item" : " itens");
                int h = 17;
                foreach (char c in name) h = h * 31 + c;
                h = h < 0 ? -h : h;
                int kb = Extension switch
                {
                    "png" => 900 + h % 2400,
                    "pdf" => 60 + h % 400,
                    _ => text != null ? 1 + text.Length / 900 : 1 + h % 12,
                };
                return kb >= 1024 ? (kb / 1024f).ToString("0.0") + " MB" : kb + " KB";
            }
        }

        public OSNode Child(string name)
        {
            foreach (var f in children) if (f.name == name) return f;
            return null;
        }

        public OSNode Add(OSNode n)
        {
            n.parent = this;
            children.Add(n);
            return n;
        }
    }

    /// <summary>
    /// Tree of folders and files of the notebook (/home/voce). Plain class, one per notebook.
    /// The names come from PantheonScript; the texts of the files are in FileScript.
    /// </summary>
    public class FileSystem
    {
        public OSNode Root { get; } = new OSNode { name = "voce", folder = true };
        /// <summary>What went to the Trash, with the folder it came from (to restore it).</summary>
        public readonly List<OSNode> trash = new List<OSNode>();
        readonly Dictionary<OSNode, OSNode> origin = new Dictionary<OSNode, OSNode>();

        public FileSystem()
        {
            foreach (var p in PantheonScript.Folders)
            {
                if (p == "Pedido Já") continue; // it is a phone app, not a folder
                var folder = Root.Add(new OSNode { name = p, folder = true });
                if (p == "nao_abrir")
                {
                    folder.password = FileScript.DoNotOpenPassword;
                    foreach (var (name, text) in FileScript.DoNotOpen) folder.Add(new OSNode { name = name, text = text });
                    continue;
                }
                foreach (var a in PantheonScript.FilesInFolder(p))
                    folder.Add(new OSNode { name = a, text = FileScript.Text(a) });
            }
        }

        /// <summary>Finds a path relative to /home/voce, such as "Chamados/anotacoes.txt".</summary>
        public OSNode Find(string path)
        {
            var current = Root;
            if (string.IsNullOrEmpty(path)) return current;
            foreach (var part in path.Split('/'))
            {
                if (part.Length == 0) continue;
                current = current?.Child(part);
            }
            return current;
        }

        /// <summary>Tries to open a folder with a password. Right: the folder stays open forever.</summary>
        public bool Unlock(OSNode folder, string attempt)
        {
            if (folder == null || !folder.Locked || attempt?.Trim() != folder.password) return false;
            folder.password = null;
            return true;
        }

        public void ToTrash(OSNode n)
        {
            if (n?.parent == null) return;
            origin[n] = n.parent;
            n.parent.children.Remove(n);
            n.parent = null;
            trash.Add(n);
        }

        public void Restore(OSNode n)
        {
            if (!trash.Remove(n)) return;
            var destination = origin.TryGetValue(n, out var o) ? o : Root;
            origin.Remove(n);
            destination.Add(n);
        }
    }
}


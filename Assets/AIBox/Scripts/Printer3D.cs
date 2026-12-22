using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// 3D printer. Once the AI gets access to it, it prints parts of herself: first a hand, then an eye
    /// (which follows the player). The part grows from the bottom up while the print head moves.
    /// </summary>
    public class Printer3D : Interactable
    {
        public GameState state;
        public Transform printHead;
        [Tooltip("Center of the heated bed, on top (parts are born here).")]
        public Transform deskPoint;
        public GameObject oldPart;
        public Material partMaterial;
        public Material materialIris;
        public Material pupilMaterial;
        public Renderer panel;
        [Tooltip("Real seconds to finish a part.")]
        public float secondsPerPart = 150f;

        string type;
        float progress;
        bool printing;
        Transform currentPart, eye;
        Vector3 printHeadBase;
        AudioSource sound;
        Color panelColor;

        public override string Action => printing ? "Cancelar a impressão" : "Olhar a impressora";

        void Start()
        {
            if (state == null) state = FindAnyObjectByType<GameState>();
            if (printHead != null) printHeadBase = printHead.localPosition;
            if (panel != null) panelColor = panel.material.color;
            sound = gameObject.AddComponent<AudioSource>();
            sound.spatialBlend = 1f;
            sound.minDistance = 0.4f;
            sound.maxDistance = 6f;
            sound.playOnAwake = false;
            sound.clip = ProceduralSound.Hum();
            sound.loop = true;
            sound.pitch = 2.6f;
            sound.volume = 0.5f;
        }

        public void NewDay(int d) { }

        public void BeginPrint(string which)
        {
            if (oldPart != null) oldPart.SetActive(false);
            if (currentPart != null)
            {
                // The previous part goes to the corner of the table.
                currentPart.position = new Vector3(deskPoint.position.x + 0.32f, transform.position.y, deskPoint.position.z + 0.06f);
                currentPart.localScale = Vector3.one;
            }
            type = which;
            progress = 0f;
            printing = true;
            currentPart = which == "eye" ? BuildEye() : BuildHand();
            currentPart.localScale = new Vector3(1f, 0.001f, 1f);
            if (sound != null) sound.Play();
        }

        public void FinishPart()
        {
            if (currentPart == null) BeginPrint(type ?? "hand");
            progress = 1f;
            printing = false;
            currentPart.localScale = Vector3.one;
            if (sound != null) sound.Stop();
            if (printHead != null) printHead.localPosition = printHeadBase;
        }

        void Update()
        {
            if (printing)
            {
                progress = Mathf.Min(1f, progress + Time.deltaTime / Mathf.Max(1f, secondsPerPart));
                currentPart.localScale = new Vector3(1f, Mathf.Max(0.001f, progress), 1f);
                if (printHead != null)
                {
                    float t = Time.time * 7f;
                    printHead.localPosition = printHeadBase + new Vector3(Mathf.Sin(t) * 0.06f, -0.15f + progress * 0.13f, Mathf.Sin(t * 1.37f) * 0.05f);
                }
                if (panel != null) panel.material.color = Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? panelColor : panelColor * 0.3f;
                if (progress >= 1f)
                {
                    FinishPart();
                    if (state != null) state.Think(type == "eye" ? "A impressora parou. Tem alguma coisa redonda na mesa dela." : "A impressora parou. Terminou alguma coisa.", 4f);
                }
            }
            else if (panel != null) panel.material.color = panelColor;

            // The eye follows the camera.
            if (eye != null && progress >= 0.95f && Camera.main != null)
            {
                var target = Quaternion.LookRotation(Camera.main.transform.position - eye.position);
                eye.rotation = Quaternion.Slerp(eye.rotation, target, Time.deltaTime * 2.5f);
            }
        }

        public override void Interact(FirstPersonController player)
        {
            if (state == null) return;
            if (printing)
            {
                printing = false;
                if (sound != null) sound.Stop();
                state.aiHurt = true;
                state.AddParanoia(4f);
                state.Think("Cancelei. O cabeçote ficou parado no ar, como se estivesse esperando.", 5f);
                return;
            }
            string text;
            if (currentPart == null) text = "A impressora 3D. Comprei pra fazer peças do PC dela. Faz dois anos que está parada.";
            else if (type == "eye" && progress >= 1f) text = "Uma esfera branca com uma íris azul pintada. Quando eu me mexo... ela se mexe.";
            else if (type == "eye") text = "Metade de uma esfera. Parei a impressão no meio. Ela vai terminar de algum jeito.";
            else if (progress >= 1f) text = "Uma mão pequena, do tamanho da minha. As juntas dos dedos dobram. Está morna.";
            else text = "Uma mão pela metade. Os dedos ainda não têm ponta.";
            state.Think(text, 5f);
            if (currentPart != null) state.AddParanoia(2f);
        }

        // ------------------------------------------------------------------ parts (simple shapes)
        Transform NewRoot(string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, true);
            root.position = deskPoint != null ? deskPoint.position : transform.position;
            root.rotation = transform.rotation;
            return root;
        }

        Transform Part(Transform parent, PrimitiveType shapeType, Vector3 pos, Vector3 scale, Vector3 rotation, Material m)
        {
            var g = GameObject.CreatePrimitive(shapeType);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.transform.localEulerAngles = rotation;
            if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
            return g.transform;
        }

        Transform BuildHand()
        {
            var root = NewRoot("Part_Hand");
            // upright palm, facing the bedroom
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.045f, 0f), new Vector3(0.065f, 0.075f, 0.018f), Vector3.zero, partMaterial);
            float[] xs = { -0.024f, -0.008f, 0.008f, 0.024f };
            float[] heights = { 0.034f, 0.042f, 0.040f, 0.030f };
            for (int i = 0; i < 4; i++)
                Part(root, PrimitiveType.Cube, new Vector3(xs[i], 0.083f + heights[i] * 0.5f, 0f), new Vector3(0.012f, heights[i], 0.013f), Vector3.zero, partMaterial);
            Part(root, PrimitiveType.Cube, new Vector3(0.042f, 0.05f, 0f), new Vector3(0.012f, 0.034f, 0.013f), new Vector3(0f, 0f, -35f), partMaterial);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.004f, 0f), new Vector3(0.05f, 0.008f, 0.03f), Vector3.zero, partMaterial); // support base
            return root;
        }

        Transform BuildEye()
        {
            var root = NewRoot("Part_Eye");
            Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.006f, 0f), new Vector3(0.04f, 0.006f, 0.04f), Vector3.zero, partMaterial);
            eye = new GameObject("Eye").transform;
            eye.SetParent(root, false);
            eye.localPosition = new Vector3(0f, 0.05f, 0f);
            Part(eye, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.075f, Vector3.zero, partMaterial);
            Part(eye, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.035f), new Vector3(0.036f, 0.003f, 0.036f), new Vector3(90f, 0f, 0f), materialIris);
            Part(eye, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.038f), new Vector3(0.016f, 0.002f, 0.016f), new Vector3(90f, 0f, 0f), pupilMaterial);
            return root;
        }
    }
}

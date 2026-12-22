"""Reference implementation of what the C# code does."""
import re, unicodedata, numpy as np, onnxruntime as ort
def clean(s):
    s = unicodedata.normalize('NFC', s).lower().replace('’', "'")
    return ' '.join(re.sub(r"[^a-z0-9áàâãéêíóôõúüç.,!?;:'\"()\-/+*=%&#@_$]", ' ', s).split())
def no_accents(s): return ''.join(c for c in unicodedata.normalize('NFD', s) if unicodedata.category(c) != 'Mn')
class Tok:
    def __init__(s, path):
        rows = [l.rstrip('\n').split('\t') for l in open(path, encoding='utf8')]
        s.id = {p: i for i, (p, _) in enumerate(rows)}; s.sc = [float(x) for _, x in rows]
        s.unk = min(s.sc) - 10; s.maxlen = max(map(len, s.id))
    def __call__(s, text, limit=64):
        ids = [0]
        for w in clean(text).split():
            w = '▁' + w; n = len(w); best = [0.0] + [-1e18] * n; back = [None] * (n + 1)
            for i in range(n):
                for j in range(i + 1, min(n, i + s.maxlen) + 1):
                    k = s.id.get(w[i:j]); v = s.sc[k] if k is not None else (s.unk if j == i + 1 else None)
                    if v is not None and best[i] + v > best[j]: best[j] = best[i] + v; back[j] = (i, 3 if k is None else k)
            seq = []; j = n
            while j: i, k = back[j]; seq.append(k); j = i
            for k in reversed(seq):
                if not (k == 3 and ids[-1] == 3): ids.append(k)
        return ids[:limit - 1] + [2]
class Encoder:
    def __init__(s, folder, name='lume_encoder.onnx'):
        o = ort.SessionOptions(); o.intra_op_num_threads = 2
        s.tok = Tok(folder + '/lume_vocab.txt'); s.ses = ort.InferenceSession(folder + '/' + name, o)
    def __call__(s, texts):
        out = []
        for t in texts:
            ids = np.array([s.tok(t)], dtype=np.int64); d = dict(input_ids=ids, attention_mask=np.ones_like(ids), token_type_ids=np.zeros_like(ids))
            u = s.ses.run(None, {i.name: d[i.name] for i in s.ses.get_inputs()})[0][0].mean(0); out.append(u / np.linalg.norm(u))
        return np.array(out, dtype=np.float32)
def read(path): return [l.rstrip('\n').split('\t') for l in open(path, encoding='utf8')][1:]

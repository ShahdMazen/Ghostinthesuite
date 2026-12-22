# Run after V2 inference in the same Kaggle notebook.
from pathlib import Path
import numpy as np
import pandas as pd

def blend_vit(vit, root, output):
    names = ["ViT", "DenseNet", "ResNet"]
    truth = np.asarray(y_val).reshape(-1)
    assert np.array_equal(truth, val_df["label_id"].to_numpy())
    assert len(CLASS_NAMES) == 11 and test_df.image_id.is_unique
    def load(split, v, count):
        arrays = [v]
        for name in names[1:]:
            files = list(root.rglob(f"{name.lower()}_{split}.npy"))
            if len(files) != 1:
                raise ValueError(f"Expected one {name} {split} file under {root}, found {files}")
            arrays.append(np.load(files[0], allow_pickle=False))
        for name, a in zip(names, arrays):
            if (a.shape != (count, 11) or not np.isfinite(a).all() or
                a.min() < 0 or not np.allclose(a.sum(1), 1, atol=0.002)):
                raise ValueError(f"Check {name} {split} probabilities and shape: {a.shape}")
        return np.stack(arrays).astype(np.float64)

    val = load("val", vit[0][1], len(truth))
    test = load("test", vit[1][1], len(test_df))
    for name, a in zip(names, val):
        print(name, "validation accuracy", f"{(a.argmax(1)==truth).mean():.4%}")
    # Agreement is a sanity check only. Verify source IDs and class order separately.
    for split, a in [("val", val), ("test", test)]:
        pred = a.argmax(2)
        for i in (1, 2):
            agreement = (pred[0] == pred[i]).mean()
            print(split, names[i], "agreement with ViT", f"{agreement:.2%}")
            if agreement < .80:
                raise ValueError("Low agreement. Check image order, split and CLASS_NAMES before blending.")

    def mix(a, w):
        return (a * np.asarray(w)[:, None, None]).sum(0)
    equal = (1/3,)*3
    weights = [equal] + [(i/10, j/10, (10-i-j)/10)
                         for i in range(11) for j in range(11-i)]
    def score(w):
        return (mix(val, w).argmax(1) == truth).mean()
    # Prefer the most balanced weights on ties.
    best = max(weights, key=lambda w: (score(w), -np.var(w)))
    output.mkdir(exist_ok=True, parents=True)
    for tag, w in [("equal", equal), ("best", best)]:
        print(tag, dict(zip(names,w)), f"validation {score(w):.4%}")
        out = test_df[["image_id"]].copy()
        out["label"] = np.asarray(CLASS_NAMES)[mix(test,w).argmax(1)]
        path = output / f"submission_vit_{tag}.csv"
        out.to_csv(path, index=False)
        print(path)

blend_vit(results_v2["vit"], Path("/kaggle/input"), Path("/kaggle/working"))

"""Обучение MLP для длинных нард (контракт 03: 198 входов -> 1 вероятность победы ходящего).

Запуск: python tools/train-long/train_long.py <dataset-dir> <output.onnx>
Данные готовит C#-генератор tools/train-long/LongDataGen (features.bin float32, labels.bin uint8).
"""
import sys
import numpy as np
import onnx
from onnx import helper, TensorProto, numpy_helper


def glorot(rng, fan_in, fan_out):
    limit = np.sqrt(6.0 / (fan_in + fan_out))
    return rng.uniform(-limit, limit, size=(fan_out, fan_in)).astype(np.float32)


def main():
    dataset_dir, output_path = sys.argv[1], sys.argv[2]
    rng = np.random.default_rng(20261219)
    x = np.fromfile(f"{dataset_dir}/features.bin", dtype=np.float32).reshape(-1, 198)
    y = np.fromfile(f"{dataset_dir}/labels.bin", dtype=np.uint8).astype(np.float32).reshape(-1, 1)
    order = rng.permutation(len(x))
    x, y = x[order], y[order]
    split = int(len(x) * 0.9)
    x_train, y_train = x[:split], y[:split]
    x_val, y_val = x[split:], y[split:]
    print(f"rows={len(x)} train={len(x_train)} val={len(x_val)} positive_share={y.mean():.3f}")

    dims = [198, 64, 32, 1]
    w1 = glorot(rng, dims[0], dims[1]); b1 = np.zeros(dims[1], dtype=np.float32)
    w2 = glorot(rng, dims[1], dims[2]); b2 = np.zeros(dims[2], dtype=np.float32)
    w3 = glorot(rng, dims[2], dims[3]); b3 = np.zeros(dims[3], dtype=np.float32)
    params = [w1, b1, w2, b2, w3, b3]
    m = [np.zeros_like(p) for p in params]
    v = [np.zeros_like(p) for p in params]
    lr = 1.5e-3
    beta1, beta2, eps = 0.9, 0.999, 1e-8
    step = 0
    best_val = float("inf")
    best = None
    batch = 256
    epochs = 30
    for epoch in range(epochs):
        idx = rng.permutation(len(x_train))
        for start in range(0, len(x_train), batch):
            batch_idx = idx[start:start + batch]
            xb, yb = x_train[batch_idx], y_train[batch_idx]
            h1 = np.maximum(0, xb @ w1.T + b1)
            h2 = np.maximum(0, h1 @ w2.T + b2)
            z = h2 @ w3.T + b3
            p = 1.0 / (1.0 + np.exp(-np.clip(z, -30, 30)))
            dz = (p - yb) / len(xb)
            dw3 = dz.T @ h2; db3 = dz.sum(axis=0)
            dh2 = (dz @ w3) * (h2 > 0)
            dw2 = dh2.T @ h1; db2 = dh2.sum(axis=0)
            dh1 = (dh2 @ w2) * (h1 > 0)
            dw1 = dh1.T @ xb; db1 = dh1.sum(axis=0)
            grads = [dw1, db1, dw2, db2, dw3, db3]
            step += 1
            for i, (param, grad) in enumerate(zip(params, grads)):
                m[i] = beta1 * m[i] + (1 - beta1) * grad
                v[i] = beta2 * v[i] + (1 - beta2) * (grad * grad)
                m_hat = m[i] / (1 - beta1 ** step)
                v_hat = v[i] / (1 - beta2 ** step)
                param -= lr * m_hat / (np.sqrt(v_hat) + eps)
        h1 = np.maximum(0, x_val @ w1.T + b1)
        h2 = np.maximum(0, h1 @ w2.T + b2)
        z = h2 @ w3.T + b3
        p = 1.0 / (1.0 + np.exp(-np.clip(z, -30, 30)))
        loss = -np.mean(y_val * np.log(np.clip(p, 1e-7, 1)) + (1 - y_val) * np.log(np.clip(1 - p, 1e-7, 1)))
        acc = np.mean((p > 0.5) == y_val)
        if loss < best_val:
            best_val = loss
            best = [param.copy() for param in params]
        if epoch % 5 == 0 or epoch == epochs - 1:
            print(f"epoch={epoch} val_loss={loss:.4f} val_acc={acc:.4f} best={best_val:.4f}")
    w1, b1, w2, b2, w3, b3 = best
    h1 = np.maximum(0, x_val @ w1.T + b1)
    h2 = np.maximum(0, h1 @ w2.T + b2)
    p = 1.0 / (1.0 + np.exp(-np.clip(h2 @ w3.T + b3, -30, 30)))
    print(f"final val_acc={np.mean((p > 0.5) == y_val):.4f} val_loss={best_val:.4f}")

    def initializer(name, array):
        return numpy_helper.from_array(np.asarray(array, dtype=np.float32), name=name)

    inputs = [helper.make_tensor_value_info("input", TensorProto.FLOAT, ["N", 198])]
    outputs = [helper.make_tensor_value_info("output", TensorProto.FLOAT, ["N", 1])]
    initializers = [
        initializer("w1", w1), initializer("b1", b1),
        initializer("w2", w2), initializer("b2", b2),
        initializer("w3", w3), initializer("b3", b3),
    ]
    nodes = [
        helper.make_node("Gemm", ["input", "w1", "b1"], ["h1_pre"], transB=1),
        helper.make_node("Relu", ["h1_pre"], ["h1"]),
        helper.make_node("Gemm", ["h1", "w2", "b2"], ["h2_pre"], transB=1),
        helper.make_node("Relu", ["h2_pre"], ["h2"]),
        helper.make_node("Gemm", ["h2", "w3", "b3"], ["logit"], transB=1),
        helper.make_node("Sigmoid", ["logit"], ["output"]),
    ]
    graph = helper.make_graph(nodes, "nardy-long", inputs, outputs, initializers)
    model = helper.make_model(graph, opset_imports=[helper.make_opsetid("", 13)])
    model.ir_version = 8
    onnx.checker.check_model(model)
    onnx.save(model, output_path)
    print(f"saved {output_path}")


if __name__ == "__main__":
    main()

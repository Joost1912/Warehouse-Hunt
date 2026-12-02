"""Model registry: @model("Category", lod=ratio) registers a builder returning an MB."""
REGISTRY = {}


def model(category, lod=0.0, name=None):
    def deco(fn):
        n = name or fn.__name__
        REGISTRY[n] = {"category": category, "lod": lod, "fn": fn}
        return fn
    return deco


def register(name, category, fn, lod=0.0):
    REGISTRY[name] = {"category": category, "lod": lod, "fn": fn}

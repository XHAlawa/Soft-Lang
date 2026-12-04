export type Cleanup = () => void;
export interface Signal<T> {
    get(): T;
    set(next: T): void;
    update(fn: (value: T) => T): void;
    subscribe(fn: () => void): Cleanup;
}
export interface ReadonlySignal<T> {
    get(): T;
    subscribe(fn: () => void): Cleanup;
}
interface Source { observers: Set<Observer>; listeners: Set<() => void>; listener: Observer | null; }

interface Observer { sources: Set<Source>; notify(): void; run(): void; }

let activeObserver: Observer | null = null;
const pending = new Set<Observer>();
let batchDepth = 0;
let flushQueued = false;

function scheduleFlush(): void {
    if (flushQueued) return;
    flushQueued = true;
    queueMicrotask(flush);
}

function enqueue(observer: Observer): void {
    pending.add(observer);
    if (batchDepth === 0) scheduleFlush();
}

function flush(): void {
    flushQueued = false;
    if (batchDepth > 0) return;
    const queue = Array.from(pending);
    pending.clear();
    for (const observer of queue) observer.run();
}

function track(source: Source): void {
    if (!activeObserver) return;
    if (activeObserver.sources.has(source)) return;
    activeObserver.sources.add(source);
    source.observers.add(activeObserver);
}

function detach(observer: Observer): void {
    for (const source of observer.sources) source.observers.delete(observer);
    observer.sources.clear();
}

function listen(source: Source, fn: () => void): Cleanup {
    if (!source.listener) {
        const node: Observer = {
            sources: new Set<Source>([source]),
            notify: () => enqueue(node),
            run: () => {
                for (const listener of Array.from(source.listeners)) listener();
            },
        };
        source.listener = node;
        source.observers.add(node);
    }
    source.listeners.add(fn);
    return () => {
        if (!source.listeners.delete(fn)) return;
        const node = source.listener;
        if (source.listeners.size === 0 && node) {
            detach(node);
            pending.delete(node);
            source.listener = null;
        }
    };
}

export function signal<T>(initial: T): Signal<T> {
    let value = initial;
    const source: Source = { observers: new Set<Observer>(), listeners: new Set<() => void>(), listener: null };

    const setValue = (next: T): void => {
        if (Object.is(next, value)) return;
        value = next;
        for (const observer of Array.from(source.observers)) observer.notify();
    };

    return {
        get(): T {
            track(source);
            return value;
        },
        set(next: T): void {
            setValue(next);
        },
        update(fn: (value: T) => T): void {
            setValue(fn(value));
        },
        subscribe(fn: () => void): Cleanup {
            return listen(source, fn);
        },
    };
}

export function computed<T>(fn: () => T): ReadonlySignal<T> {
    let value!: T;
    let dirty = true;
    const source: Source = { observers: new Set<Observer>(), listeners: new Set<() => void>(), listener: null };

    const node: Observer = {
        sources: new Set<Source>(),
        notify: () => {
            dirty = true;
            for (const observer of Array.from(source.observers)) observer.notify();
        },
        run: () => {
            detach(node);
            const previous = activeObserver;
            activeObserver = node;
            try {
                value = fn();
            } finally {
                activeObserver = previous;
            }
            dirty = false;
        },
    };

    node.run();

    return {
        get(): T {
            if (dirty) node.run();
            track(source);
            return value;
        },
        subscribe(fn: () => void): Cleanup {
            return listen(source, fn);
        },
    };
}

export function effect(fn: () => void): Cleanup {
    let disposed = false;
    const node: Observer = {
        sources: new Set<Source>(),
        notify: () => {
            if (!disposed) enqueue(node);
        },
        run: () => {
            if (disposed) return;
            detach(node);
            const previous = activeObserver;
            activeObserver = node;
            try {
                fn();
            } finally {
                activeObserver = previous;
            }
        },
    };

    node.run();

    return () => {
        if (disposed) return;
        disposed = true;
        detach(node);
        pending.delete(node);
    };
}

export function batch(fn: () => void): void {
    batchDepth++;
    try {
        fn();
    } finally {
        batchDepth--;
        if (batchDepth === 0 && pending.size > 0) scheduleFlush();
    }
}

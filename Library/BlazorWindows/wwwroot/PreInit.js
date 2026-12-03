export const originalAddEventListener = document.addEventListener;

export var preInitEventListeners = [];

function customAddEventListener(type, listener, options) {
    preInitEventListeners.push([type, listener, options]);
    originalAddEventListener.call(this, type, listener, options);
}

export function PreInit() {
    document.addEventListener = customAddEventListener;
}

import { PreInit } from "./PreInit.js";

var initialized = false;

export function beforeWebStart(options) {
    if (initialized) {
        return;
    }
    initialized = true;

    PreInit();
}

export function beforeStart(options, extensions) {
    if (initialized) {
        return;
    }
    initialized = true;

    PreInit();
}

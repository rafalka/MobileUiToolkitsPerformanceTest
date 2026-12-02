package com.example.uiperformancetestreactnative.perf

import android.os.Handler
import android.os.Looper
import android.view.Choreographer
import com.facebook.react.bridge.Promise
import com.facebook.react.bridge.ReactApplicationContext
import com.facebook.react.bridge.UiThreadUtil

/**
 * Frame timing helpers for the performance tests.
 *
 * [awaitFrameDrawn] is called from JS after React has committed generated UI. Fabric mounts the
 * committed tree on the UI thread in its next Choreographer frame callback, and Android measures,
 * lays out and draws it in that frame's traversal. A message posted from a frame callback runs after
 * that traversal — the same end point the Compose app uses (`awaitFrameCompleted`).
 */
class PerfFrameModule(reactContext: ReactApplicationContext) : NativePerfFrameSpec(reactContext) {

  private val mainHandler = Handler(Looper.getMainLooper())

  override fun getName(): String = NAME

  override fun awaitFrameDrawn(promise: Promise) {
    UiThreadUtil.runOnUiThread {
      Choreographer.getInstance().postFrameCallback {
        mainHandler.post { promise.resolve(null) }
      }
    }
  }

  override fun collectGarbage() {
    System.gc()
    System.runFinalization()
    System.gc()
  }

  companion object {
    const val NAME = "PerfFrame"
  }
}

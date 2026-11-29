package com.example.uiperformancetestdroid.benchmarks

import com.google.gson.Gson
import com.google.gson.annotations.SerializedName

/**
 * Workload sizes for language microbenchmarks, loaded from repository-root
 * [LanguageBenchmarks.json] (packaged as an app asset).
 */
data class LanguageBenchmarkSettings(
    @SerializedName("IntegerLoopIterations")
    var integerLoopIterations: Int = 50_000_000,
    @SerializedName("FloatingPointIterations")
    var floatingPointIterations: Int = 20_000_000,
    @SerializedName("MethodCallIterations")
    var methodCallIterations: Int = 30_000_000,
    @SerializedName("ArrayElementCount")
    var arrayElementCount: Int = 2_000_000,
    @SerializedName("SpanElementCount")
    var spanElementCount: Int = 512,
    @SerializedName("SpanOuterIterations")
    var spanOuterIterations: Int = 200_000,
    @SerializedName("UnsafeElementCount")
    var unsafeElementCount: Int = 2_000_000,
) {
    fun validate() {
        require(integerLoopIterations > 0) { "IntegerLoopIterations must be positive." }
        require(floatingPointIterations > 0) { "FloatingPointIterations must be positive." }
        require(methodCallIterations > 0) { "MethodCallIterations must be positive." }
        require(arrayElementCount > 0) { "ArrayElementCount must be positive." }
        require(spanElementCount > 0) { "SpanElementCount must be positive." }
        require(spanOuterIterations > 0) { "SpanOuterIterations must be positive." }
        require(unsafeElementCount > 0) { "UnsafeElementCount must be positive." }
    }

    companion object {
        const val ASSET_FILE_NAME = "LanguageBenchmarks.json"

        fun fromJson(json: String): LanguageBenchmarkSettings {
            require(json.isNotBlank()) { "JSON payload is empty." }
            val settings = Gson().fromJson(json, LanguageBenchmarkSettings::class.java)
                ?: throw IllegalStateException("Failed to deserialize $ASSET_FILE_NAME.")
            settings.validate()
            return settings
        }
    }
}

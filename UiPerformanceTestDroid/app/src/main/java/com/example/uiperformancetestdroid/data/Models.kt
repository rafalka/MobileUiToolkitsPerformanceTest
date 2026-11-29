package com.example.uiperformancetestdroid.data

import com.google.gson.annotations.SerializedName

data class ScheduleEmployeeVm(
    val Name: String,
    @SerializedName("StartTime")
    val StartTime: String,
    @SerializedName("EndTime")
    val EndTime: String
)

data class LocationsScheduleVm(
    val Store: String,
    @SerializedName("EmployeeSchedules")
    val EmployeeSchedules: List<ScheduleEmployeeVm>
)


package com.example.uiperformancetestdroidjava.models;

import com.google.gson.annotations.SerializedName;

/**
 * Represents an employee schedule entry with basic shift information.
 * Contains the employee's name, start time, and end time for a specific shift.
 */
public class ScheduleEmployeeVm {
    @SerializedName("Name")
    public String name;
    @SerializedName("StartTime")
    public String startTime;
    @SerializedName("EndTime")
    public String endTime;

    public ScheduleEmployeeVm() {
    }

    public ScheduleEmployeeVm(String name, String startTime, String endTime) {
        this.name = name;
        this.startTime = startTime;
        this.endTime = endTime;
    }

    /**
     * Gets the full name of the employee.
     * 
     * @return The employee's name
     */
    public String getName() {
        return name;
    }

    public void setName(String name) {
        this.name = name;
    }

    /**
     * Gets the start time of the employee's shift.
     * Format is typically "HH:MM AM/PM" (e.g., "9:30 AM").
     * 
     * @return The shift start time
     */
    public String getStartTime() {
        return startTime;
    }

    public void setStartTime(String startTime) {
        this.startTime = startTime;
    }

    /**
     * Gets the end time of the employee's shift.
     * Format is typically "HH:MM AM/PM" (e.g., "5:30 PM").
     * 
     * @return The shift end time
     */
    public String getEndTime() {
        return endTime;
    }

    public void setEndTime(String endTime) {
        this.endTime = endTime;
    }
}


package com.example.uiperformancetestdroidjava.models;

import com.google.gson.annotations.SerializedName;

import java.util.ArrayList;
import java.util.List;

/**
 * Represents a location's schedule containing all employee schedules for that store.
 * This model groups employee schedules by store location, allowing for efficient
 * display and management of schedules organized by physical location.
 */
public class LocationsScheduleVm {
    @SerializedName("Store")
    public String store;
    @SerializedName("EmployeeSchedules")
    public List<ScheduleEmployeeVm> employeeSchedules;

    public LocationsScheduleVm() {
        this.employeeSchedules = new ArrayList<>();
    }

    public LocationsScheduleVm(String Store, List<ScheduleEmployeeVm> EmployeeSchedules) {
        this.store = Store;
        this.employeeSchedules = EmployeeSchedules != null ? EmployeeSchedules : new ArrayList<>();
    }

    /**
     * Gets the store identifier and name.
     * Format is typically "XXX Store Name" (e.g., "100 Maple Grove").
     * 
     * @return The store identifier and name
     */
    public String getStore() {
        return store;
    }

    public void setStore(String store) {
        this.store = store;
    }

    /**
     * Gets the list of employee schedules for this store.
     * Each entry represents a single employee's shift schedule.
     * 
     * @return The list of employee schedules
     */
    public List<ScheduleEmployeeVm> getEmployeeSchedules() {
        return employeeSchedules;
    }

    public void setEmployeeSchedules(List<ScheduleEmployeeVm> employeeSchedules) {
        this.employeeSchedules = employeeSchedules != null ? employeeSchedules : new ArrayList<>();
    }
}


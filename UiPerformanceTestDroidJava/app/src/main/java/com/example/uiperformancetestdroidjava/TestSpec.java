package com.example.uiperformancetestdroidjava;

/**
 * Represents a test specification with a title, description, test action, and optional prepare/finalize actions.
 * Used to define test cases that can be executed with timing and logging.
 */
public class TestSpec {
    private String title;
    private String description;
    private Runnable testAction;
    private Runnable prepareAction;
    private Runnable finalizeAction;

    public TestSpec(String title, String description, Runnable testAction) {
        this.title = title;
        this.description = description;
        this.testAction = testAction;
    }

    public TestSpec(String title, String description, Runnable testAction, Runnable prepareAction) {
        this.title = title;
        this.description = description;
        this.testAction = testAction;
        this.prepareAction = prepareAction;
    }

    public TestSpec(String title, String description, Runnable testAction, Runnable prepareAction, Runnable finalizeAction) {
        this.title = title;
        this.description = description;
        this.testAction = testAction;
        this.prepareAction = prepareAction;
        this.finalizeAction = finalizeAction;
    }

    public String getTitle() {
        return title;
    }

    public String getDescription() {
        return description;
    }

    public Runnable getTestAction() {
        return testAction;
    }

    public Runnable getPrepareAction() {
        return prepareAction;
    }

    public Runnable getFinalizeAction() {
        return finalizeAction;
    }
}


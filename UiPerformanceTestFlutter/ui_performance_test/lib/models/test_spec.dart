/// Represents a test specification with a title, description, test action, and optional prepare/finalize actions.
/// Used to define test cases that can be executed with timing and logging.
class TestSpec {
  final String title;
  final String description;
  final Future<void> Function() testAction;
  final Future<void> Function()? prepareAction;
  final Future<void> Function()? finalizeAction;

  TestSpec(
    this.title,
    this.description,
    this.testAction, {
    this.prepareAction,
    this.finalizeAction,
  });
}

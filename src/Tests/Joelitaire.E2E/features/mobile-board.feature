@touch
Feature: Mobile Single Player controls
  Scenario: A player can select a waste card with touch
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    Then the whole board fits in narrow portrait
    When the player taps the stock and selects the top waste card
    Then the whole board fits in narrow portrait
    And tapping the selected card again clears selection

  Scenario: Help and the same game board are usable after rotating to landscape
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    Then the player can use Help in portrait and landscape
    And the landscape board fits beside the stock and accepts a draw
    And a long face-up column stays readable and scrolls vertically

  Scenario: The portrait toolbar keeps the timer and Undo within reach
    Given a player creates an account and signs in
    When the player starts a timed portrait deal from Home
    Then the toolbar keeps the timer and Undo visible during play
    And Concede is available from More actions
    And the compact landscape header shows the score, timer, and actions

  @chromium-only
  Scenario: Canceling a touch drag leaves the board unchanged
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    And the player taps the stock and selects the top waste card
    Then canceling a touch drag leaves the board unchanged

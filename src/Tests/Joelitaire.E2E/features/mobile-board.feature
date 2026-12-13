@touch
Feature: Mobile Single Player controls
  Scenario: A player can select a waste card with touch
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    And the player taps the stock and selects the top waste card
    Then tapping the selected card again clears selection

  @chromium-only
  Scenario: Canceling a touch drag leaves the board unchanged
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    And the player taps the stock and selects the top waste card
    Then canceling a touch drag leaves the board unchanged

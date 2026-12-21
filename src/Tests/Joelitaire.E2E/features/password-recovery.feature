@password-recovery
Feature: Password recovery
  Scenario: A player resets their password through confirmed email and signs in again
    Given a player has a confirmed email and two signed-in browsers
    When the player signs out in one browser and resets their password through the emailed link
    Then the other browser's session is revoked
    And the player can sign in with the new password

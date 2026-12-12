Feature: Bot Exhibition
  Scenario: A player races a Quick bot and resumes their saved board
    Given a player creates an account and signs in
    When the player starts a verified Draw Three bot race with Quick difficulty and elapsed time
    And draws from stock in the bot race
    Then the bot publishes progress while the player's draw remains unchanged
    When the player returns Home and resumes the bot race
    Then the bot race restores the player's stock and waste cards


Feature: Account pages
  Scenario: The player can navigate the account pages at desktop and narrow widths
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    And the player concedes the deal
    And the player opens Profile from Home
    Then account pages have readable cards and navigation at desktop and narrow widths

  Scenario: A free player previews a supporter deck and plays with Classic
    Given an anonymous visitor can load a deck preview
    And a player creates an account and signs in
    When the player opens Profile from Home
    And the player previews the Pelagic Atlas supporter deck
    And the player returns Home
    And the player starts a Draw Three deal from Home
    And the player reloads the game
    Then the stock displays the Classic card back

Feature: Account pages
  Scenario: The player can navigate the account pages at desktop and narrow widths
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    And the player concedes the deal
    And the player opens Profile from Home
    Then account pages have readable cards and navigation at desktop and narrow widths

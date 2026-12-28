Feature: Installable web app
  Scenario: Joelitaire publishes its home-screen installation assets
    Given a visitor opens Joelitaire over HTTPS
    Then the app advertises a standalone launch with valid home-screen icons

  Scenario: A visitor can read account help and privacy information
    Given a visitor opens Joelitaire over HTTPS
    Then public support and privacy information is available before sign-in

  Scenario: A player changes appearance during a deal
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    Then the board stays readable in light and dark mode and remembers the chosen appearance
    And light and dark illustrated card faces keep their contrast and selection outlines in both appearances

  Scenario: A player uses menus with the keyboard in both appearances
    Given a player creates an account and signs in
    Then the home and profile controls have visible keyboard focus in both appearances

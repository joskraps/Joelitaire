Feature: Account deletion
  Scenario: A player permanently deletes their account and registers again with the released username
    Given a player registers an account for deletion
    When the player starts a Draw Three deal from Home
    And the player confirms permanent deletion in Profile
    Then the deleted credentials are rejected and a fresh account can use the same username

import Foundation

/// Root schema for phonetic_mappings.json.
public struct MappingConfig: Codable, Sendable {
    public let version: String
    public let source: String
    public let orderNames: [String]
    public let amharic: AmharicSection
    public let unicodeExtensions: UnicodeExtensionsSection
}

public struct AmharicSection: Codable, Sendable {
    public let families: [CharacterFamily]
    public let punctuation: [MappingEntry]
    public let numbers: [MappingEntry]
}

public struct UnicodeExtensionsSection: Codable, Sendable {
    public let groups: [CharacterGroup]
}

public struct CharacterFamily: Codable, Identifiable, Sendable {
    public var id: String { name }
    public let name: String
    public let entries: [MappingEntry]
}

public struct CharacterGroup: Codable, Identifiable, Sendable {
    public var id: String { name }
    public let name: String
    public let entries: [MappingEntry]
}

public struct MappingEntry: Codable, Identifiable, Sendable {
    public var id: String { "\(char)-\(keysDisplay)" }
    public let order: Int?
    public let keys: [String]
    public let char: String
    public let description: String?

    public init(order: Int? = nil, keys: [String], char: String, description: String? = nil) {
        self.order = order
        self.keys = keys
        self.char = char
        self.description = description
    }

    public var keysDisplay: String {
        keys.joined(separator: " / ")
    }
}

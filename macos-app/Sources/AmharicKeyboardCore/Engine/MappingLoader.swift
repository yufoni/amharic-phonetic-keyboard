import Foundation

public enum MappingLoaderError: Error, LocalizedError {
    case resourceNotFound
    case decodeFailed(Error)

    public var errorDescription: String? {
        switch self {
        case .resourceNotFound:
            return "Could not locate phonetic_mappings.json in app or SwiftPM module resources."
        case .decodeFailed(let err):
            return "Failed to decode phonetic_mappings.json: \(err.localizedDescription)"
        }
    }
}

/// Loads phonetic_mappings.json from the app bundle or SwiftPM module bundle and enumerates active mappings.
public enum MappingLoader {
    public static func loadBundled() throws -> MappingConfig {
        if let mainUrl = Bundle.main.url(forResource: "phonetic_mappings", withExtension: "json") {
            return try load(from: mainUrl)
        }
        if let resourceUrl = Bundle.main.resourceURL?
            .appendingPathComponent("AmharicKeyboard_AmharicKeyboardCore.bundle")
            .appendingPathComponent("phonetic_mappings.json"),
           FileManager.default.fileExists(atPath: resourceUrl.path) {
            return try load(from: resourceUrl)
        }
        if let moduleUrl = Bundle.module.url(forResource: "phonetic_mappings", withExtension: "json") {
            return try load(from: moduleUrl)
        }
        throw MappingLoaderError.resourceNotFound
    }

    public static func load(from url: URL) throws -> MappingConfig {
        do {
            let data = try Data(contentsOf: url)
            return try JSONDecoder().decode(MappingConfig.self, from: data)
        } catch {
            throw MappingLoaderError.decodeFailed(error)
        }
    }

    public static func enumerateMappings(config: MappingConfig, mode: KeyboardMode) -> [(sequence: String, output: String)] {
        guard mode != .english else { return [] }

        var result: [(String, String)] = []

        for family in config.amharic.families {
            for entry in family.entries {
                for key in entry.keys {
                    result.append((key, entry.char))
                }
            }
        }

        for entry in config.amharic.punctuation {
            for key in entry.keys {
                result.append((key, entry.char))
            }
        }

        for entry in config.amharic.numbers {
            for key in entry.keys {
                result.append((key, entry.char))
            }
        }

        guard mode == .unicode else { return result }

        for group in config.unicodeExtensions.groups {
            for entry in group.entries {
                for key in entry.keys {
                    result.append((key, entry.char))
                }
            }
        }

        return result
    }
}
